"""Offline Windows gate for shipped Win64 ZIPs, the viewer and its local Agent bridge."""

import argparse
import hashlib
import json
import os
import queue
import re
import subprocess as sp
import tempfile
import threading
import zipfile
from contextlib import contextmanager
from pathlib import Path

from playwright.sync_api import sync_playwright
import test_viewer
import test_scale

ROOT = Path(__file__).resolve().parents[1]
VERSION = (ROOT / "VERSION").read_text("ascii").strip()
LEGACY = ROOT / "docs" / "westminster.html"
READY = "document.documentElement.dataset.ready==='1'"
EDITIONS = ("contour-to-3d-lite", "contour-to-3d")


def check(value, message):
    if not value:
        raise AssertionError(message)


def fixtures(skill, folder):
    """Reuse only public map data. Rebuild the code from the edition under test."""
    old = LEGACY.read_text("utf8")

    def raw(prefix):
        payload = old.split(prefix, 1)[1]
        _, end = json.JSONDecoder().raw_decode(payload)
        return payload[:end].replace("</", "<\\/")

    text = (skill / "assets/viewer.html").read_text("utf8")
    text = text.replace("__LABELS__", (skill / "assets/labels.js").read_text("utf-8-sig"))
    text = text.replace("__DATA__", raw("const D="))
    evidence = 'id="ct3Evidence">'
    text = text.replace(evidence + "null", evidence + raw("mapEvidence="))
    check('id="ct3Evidence">{"' in text, "missing London evidence")
    current = folder / "current.html"
    check("function buildForm(" in old, "legacy sample no longer contains 2.0 viewer")
    # Neither the live bridge nor the evidence decoder should rely on function names.
    current.write_text(re.sub(r"\bbuildForm\b", "buildForTest", text), encoding="utf8")
    legacy = folder / "legacy.html"
    legacy.write_text(old.replace("function buildForm(", "function buildForm ("), encoding="utf8")
    unsupported = folder / "unsupported.html"
    unsupported.write_text(
        text.replace("1 live regions layers", "9 live regions layers", 1), encoding="utf8"
    )
    return current, legacy, unsupported


def invoke(cmd, cwd):
    return sp.run(
        cmd,
        cwd=cwd,
        encoding="utf8",
        errors="replace",
        timeout=40,
        stdout=sp.PIPE,
        stderr=sp.STDOUT,
        env=dict(os.environ, LOCALAPPDATA=str(cwd)),
    )


@contextmanager
def connected(browser, exe, file):
    errors = []
    page = browser.new_page(viewport={"width": 1440, "height": 900})
    page.on("pageerror", lambda e: errors.append(str(e)))
    controller = sp.Popen(
        [exe, "-Live", file],
        cwd=file.parent,
        stdout=sp.PIPE,
        stderr=sp.STDOUT,
        encoding="utf8",
        errors="replace",
        env=dict(os.environ, LOCALAPPDATA=str(file.parent)),
    )
    try:
        q = queue.Queue()
        threading.Thread(
            target=lambda: q.put(controller.stdout.readline().strip()), daemon=True
        ).start()
        url = q.get(timeout=25)
        check(url.startswith("http://127.0.0.1:"), "Live did not return a loopback URL")
        page.goto(url, wait_until="domcontentloaded")
        page.wait_for_function(READY + " && annotations.travel.current().waterState!=='loading'")
        page.wait_for_timeout(600)

        def put(*args, reject=False):
            result = invoke([exe, "-Put", file, *args], file.parent)
            output = result.stdout.strip()
            if reject:
                check(result.returncode == 2 and "Rejected:" in output, output)
                return output
            check(result.returncode == 0 and "Applied:" in output, (args[:2], output[:230]))
            return (
                json.loads(output.split("Applied: tool. ", 1)[1])
                if "Applied: tool. {" in output
                else {}
            )

        yield page, put
        check(not errors, errors)
    finally:
        page.close()
        if controller.poll() is None:
            controller.terminate()
        controller.wait(10)
        controller.stdout.close()


def save(page, put, path):
    with page.expect_download(timeout=15000) as downloaded:
        put("tool", "save")
    downloaded.value.save_as(path)
    page.context.set_offline(True)
    page.goto(path.as_uri())
    page.wait_for_function(READY)
    page.wait_for_timeout(450)
    return page.evaluate("annotations.assets.snapshot().items.map(v=>[v.label,v.u,v.v,v.m])")


def london(browser, exe, folder, pages):
    current, legacy, bad = pages
    rejected = invoke([exe, "-Live", bad], folder)
    check(rejected.returncode != 0 and "Unsupported CT3" in rejected.stdout, rejected.stdout[:200])
    with connected(browser, exe, legacy) as (_, put):
        check(put("tool", "status")["buildings"] > 0, "2.0 page not supported")
    with connected(browser, exe, current) as (page, put):
        status = put("tool", "status")
        check(status["liveBuildings"] and status["buildings"] > 750, "missing live buildings")
        put("buildings", current)
        check(put("tool", "status")["buildings"] == status["buildings"], "layer changed on reload")
        put("kit", "@国会广场", "展厅", "8", "木 横体 底座 窗 玻璃门 绿坡顶")
        page.locator("#trMenu").click()
        page.locator("#mvRegion").click()
        page.wait_for_timeout(420)
        page.mouse.move(448, 301)
        page.mouse.down()
        page.mouse.move(926, 655, steps=19)
        page.mouse.up()
        page.locator("#rgConfirm").click()
        page.wait_for_timeout(650)
        region = put("tool", "scope")
        rev = str(region["revision"])
        count = region["candidates"]
        result = put("tool", "refine", rev)
        check(result["created"] == count and count >= 7, result)
        check(put("tool", "refine", rev)["created"] == 0, "duplicate models")
        check(put("tool", "objects")["total"] == count + 1, "model count")
        snapshot = "annotations.assets.snapshot().items.map(v=>[v.label,v.u,v.v,v.m])"
        placed = page.evaluate(snapshot)
        check({"大本钟", "展厅"} <= {i[0] for i in placed}, placed)
        check(placed == save(page, put, folder / "saved.html"), "models changed offline")
        check(
            page.evaluate('!!JSON.parse(document.getElementById("ct3Evidence").textContent).layers'),
            "missing map evidence on save",
        )
    print("legacy, manifest, workbench, selection, refine, repeat, offline:", count, flush=True)


def delayed_receipt(page, exe, file, put):
    # On this disposable tab, lose one HTTP acknowledgement, then deliver it after the CLI wait.
    page.evaluate(r"""() => {
      const native = window.fetch.bind(window);
      let calls = 0;
      window.fetch = (url,options) => {
        if(!/^[a-f0-9]{12}\/ok$/.test(String(url))) return native(url,options);
        if(++calls===1) return Promise.reject(new Error('ack test'));
        window.fetch = native;
        return new Promise((resolve,reject)=>setTimeout(
          ()=>native(url,options).then(resolve,reject),6000));
      };
    }""")
    response = invoke([exe, "-Put", file, "tool", "mark", "pin", "0.51,0.52", "丙"], file.parent)
    match = re.search(r"Unconfirmed.*?([a-f0-9]{12})\b", response.stdout)
    check(response.returncode != 0 and match, response.stdout[:250])
    page.wait_for_timeout(3000)
    for _ in range(2):
        receipt = invoke([exe, "-Receipt", file, match[1]], file.parent)
        check(receipt.returncode == 0 and " ok " in receipt.stdout, receipt.stdout[:190])
        check(json.loads(receipt.stdout.split(" ok ", 1)[1])["count"] == 3, "unexpected marker count")
    check(put("tool", "mark", "flag", "0.4,0.55", "丁")["count"] == 4, "marker replayed")


def travel(browser, exe, file):
    with connected(browser, exe, file) as (page, put):

        def tool(*args):
            return put("tool", *args)

        check(abs(tool("measure", "0.3,0.25", "0.55,0.75")["meters"] - 3473.111) < 0.002, "scale")
        tool("measure", "off")
        tool("mark", "flag", "0.33,0.32", "甲")
        tool("mark", "pin", "0.44,0.4", "乙")
        delayed_receipt(page, exe, file, put)
        tool("place", "plane", "0.47,0.43", "size=25,speed=200", "试飞")
        put("kit", "@湖心岛", "展厅", "8", "木 横体 底座 窗 玻璃门 绿坡顶", reject=True)
        check(tool("objects")["total"] == 1, "unexpected asset on unverified ground")
        tool("route", "甲线", "plane", "0.3,0.4;0.4,0.4", "speed=252")
        tool("route", "乙线", "plane", "0.5,0.3;0.5,0.6", "speed=324")
        tool("depart", "甲线", "23:59:58")
        tool("depart", "乙线", "+1 00:00:05")
        data = tool("times")["lines"]
        check(
            [(p["meters"], p["seconds"], p["arrival"]) for p in data]
            == [(700, 10, "+1 00:00:08"), (1800, 20, "+1 00:00:25")],
            data,
        )
        check(data[0]["earlySeconds"] == 17, data)
        check(tool("timeline", "on")["scheduled"], "schedule")
        check(tool("play")["playing"] and not tool("pause")["playing"], "transport")
        check(tool("times")["total"] == 2, "lost paused schedule")
        check(tool("resume")["playing"] and not tool("pause")["playing"], "resume")
        for mode in ["compact", "show", "off"]:
            check(tool("timeline", mode)["scheduled"] == (mode != "off"), mode)
        check(tool("routes")["total"] == 2, "routes")
        saved = file.with_name("itinerary.html")
        check(save(page, put, saved)[0][0] == "试飞", "offline asset")
        check(all(n in saved.read_text("utf8") for n in ["甲线", "乙线", "试飞"]), "offline trips")
    print("measure, delayed ACK, labels, placement, midnight, timeline, offline: OK", flush=True)


def verify_browser(browser, folder, skill, software=False):
    html = test_viewer.build(skill, folder)
    page = browser.new_page(offline=True, has_touch=True, viewport={"width": 1320, "height": 830})
    try:
        test_viewer.exercise(page, html)
        page.set_viewport_size({"width": 1440, "height": 860})
        test_scale.verify(page, folder.parent / "water/index.html")
        page.set_viewport_size({"width": 912, "height": 584})
        page.goto(html.as_uri())
        page.wait_for_function(READY)
        page.wait_for_timeout(780)
        depth = page.evaluate(Path(__file__).with_name("depth_check.js").read_text("utf8"))
        check(depth["slope"]["contact_tests"] == 5, "ground contact")
        print("depth, ground contact, motion: OK, software flag", software, flush=True)
    finally:
        page.close()


def prepare(packages, dest, name):
    import check_water

    archive = packages / (name + "-Win64.zip")
    hashes = (packages / "SHA256SUMS.txt").read_text("ascii").splitlines()
    check(hashlib.sha256(archive.read_bytes()).hexdigest() + "  " + archive.name in hashes, "digest")
    with zipfile.ZipFile(archive) as z:
        check(
            all(k.startswith(name + "/") and ".." not in k and "\\" not in k for k in z.namelist()),
            "bad path",
        )
        z.extractall(dest)
    skill = dest / name
    check((skill / "VERSION").read_text("ascii").strip() == VERSION, "wrong version")
    exe = skill / "terrain.exe"
    if name == "contour-to-3d":
        grid = invoke([skill / "terrain-grid.exe", "--version"], dest)
        check(grid.returncode == 0 and name + " " + VERSION in grid.stdout, grid.stdout)
    version = invoke([exe, "--version"], dest)
    check(version.returncode == 0 and VERSION in version.stdout, version.stdout[:160])
    for scene, sample in [
        ("water", "water/project.json"),
        ("lines", "cone/vector.json"),
        ("raster", "cone/raster.json"),
    ]:
        out = dest / scene
        proc = invoke([exe, "build", skill / "examples" / sample, "-o", out], dest)
        check(proc.returncode == 0 and (out / "index.html").is_file(), proc.stdout[:220])
        meta = json.loads((out / "report.json").read_text("utf-8-sig"))
        check(
            meta.get("version") == VERSION and meta.get("edition") == name + " " + VERSION,
            (scene, meta.get("edition")),
        )
        check(meta.get("renderer") in ("grid", "python"), scene)
    check_water.check(dest / "water")
    return skill


def run(packages):
    with sync_playwright() as w:
        launch = dict(channel=os.getenv("TEST_CHANNEL", "msedge"), headless=True)
        flags = ["--disable-background-networking", "--enable-unsafe-swiftshader"]
        gpu = w.chromium.launch(**launch, args=flags)
        cpu = w.chromium.launch(**launch, args=flags + ["--disable-webgl", "--disable-gpu"])
        for name in EDITIONS:
            print(name, flush=True)
            with tempfile.TemporaryDirectory(prefix="ct3-test-") as temp:
                folder = Path(temp)
                skill = prepare(packages.resolve(), folder, name)
                exe = skill / "map-check.exe"
                travel(gpu, exe, folder / "water/index.html")
                london(gpu, exe, folder, fixtures(skill, folder))
                for sw, browser in enumerate([gpu, cpu]):
                    verify_browser(browser, folder / ("mode" + str(sw)), skill, bool(sw))
        cpu.close()
        gpu.close()


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("packages", type=Path, help="Folder containing ZIPs and SHA256SUMS.txt")
    run(cli.parse_args().packages)
