"""Check real pointer direction and keyboard controls on a near-side marker."""

import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import uuid

from playwright.sync_api import sync_playwright


def build(skill, temporary):
    source = temporary / "source"
    shutil.copytree(skill / "examples" / "water", source)
    project = source / "project.json"
    data = json.loads(project.read_text(encoding="utf-8-sig"))
    data.update(azimuth=0, tilt=39, labels=[
        {"name": "Near", "xy": [140, 207]},
        {"name": "Far", "xy": [140, 33]},
    ])
    project.write_text(json.dumps(data), encoding="utf-8")
    output = temporary / "scene"
    if (skill / "terrain.exe").is_file():
        cmd = [str(skill / "terrain.exe")]
    else:
        cmd = [sys.executable, "-B", str(skill / "scripts" / "terrain.py")]
    subprocess.run([*cmd, "build", str(project), "-o", str(output)],
                   cwd=temporary, stdout=subprocess.DEVNULL, check=True)
    return output / "index.html"


def exercise(page, html):
    page.goto(html.as_uri(), wait_until="load")
    page.set_default_timeout(9000)
    # A visible button can precede the first frame and the position of its dot.
    page.wait_for_function("""() => {
      const pts = [...document.querySelectorAll('svg circle[cx]')];
      return pts.length >= 2 && pts[0].getBoundingClientRect().width > 0 &&
        document.querySelector('#readout').innerText.includes('方位 0°');
    }""")
    page.evaluate("""() => {
      window.testX = () => +document.querySelector('svg circle[cx]').getAttribute('cx');
      window.testZoom = () => {
        const text = document.querySelector('#distance').innerText;
        const width = document.querySelector('#ruler').getBoundingClientRect().width;
        return width / (parseFloat(text) * (text.includes('km') ? 1000 : 1));
      };
    }""")

    def settle():
        page.evaluate("""() => new Promise(resolve => requestAnimationFrame(
            () => requestAnimationFrame(() => requestAnimationFrame(() => resolve(true)))))""")

    def dot():
        settle()
        return page.evaluate("window.testX()")

    def drag(dx, dy=0, button="left"):
        page.mouse.move(612, 375)
        page.mouse.down(button=button)
        page.mouse.move(612 + dx, 375 + dy, steps=4)
        page.mouse.up(button=button)
        return dot()

    initial = page.locator("#readout").inner_text()
    center = dot()
    right = drag(68)
    left = drag(-136)
    restored = drag(68)
    assert right > center + 10 and left < center - 10, (center, right, left)
    assert abs(restored - center) < 2
    offset = drag(59, 16, "right")
    assert abs(offset - center - 59) < 2, (center, offset)
    assert page.locator("#readout").inner_text() == initial
    page.keyboard.press("r")
    assert abs(dot() - center) < 2
    page.keyboard.press("m")
    # A rounded 90-degree readout precedes the end of the easing animation.
    page.wait_for_timeout(1000)
    page.wait_for_function("document.querySelector('#readout').innerText.includes('90°')")
    settle()
    start = dot()
    assert abs(drag(-65) - start + 65) < 2
    page.keyboard.press("m")
    # A rounded 90-degree readout precedes the end of the easing animation.
    page.wait_for_timeout(1000)
    page.wait_for_function("s => document.querySelector('#readout').innerText === s", arg=initial)
    settle()
    scale = page.evaluate("window.testZoom()")
    page.locator("#in").click()
    settle()
    assert page.evaluate("window.testZoom()") > scale*1.13, (scale, page.evaluate("window.testZoom()"))
    page.locator("#out").click()
    page.wait_for_function("z => Math.abs(window.testZoom() / z - 1) < .05", arg=scale)
    visible = page.locator("#pins button:visible")
    visible.first.click()
    settle()
    assert visible.count() == 1
    visible.first.click()
    settle()
    assert visible.count() == 2
    page.keyboard.press("r")
    settle()
    client = page.context.new_cdp_session(page)
    try:
        for event, x in [("touchStart", 620), ("touchMove", 667),
                         ("touchMove", 694), ("touchEnd", None)]:
            points = [] if x is None else [{"x": x, "y": 380, "id": 1}]
            client.send("Input.dispatchTouchEvent", {"type": event, "touchPoints": points})
    finally:
        client.detach()
    touch = dot()
    assert touch > center + 10
    print("OK", initial, "near point x",
          [round(n, 2) for n in (center, right, left, restored, touch)], flush=True)


def run(paths):
    with sync_playwright() as p:
        browser = p.chromium.launch(channel=os.environ.get("TEST_CHANNEL", "msedge"),
                                    args=["--enable-unsafe-swiftshader"])
        context = browser.new_context(offline=True, has_touch=True,
                                      viewport={"width": 1320, "height": 830})
        for path in paths:
            skill = Path(path).resolve()
            print(skill.name, flush=True)
            parent = Path.cwd().resolve()
            temporary = parent / ("verify-" + uuid.uuid4().hex)
            temporary.mkdir()
            page = context.new_page()
            try:
                exercise(page, build(skill, temporary))
            finally:
                page.close()
                if temporary.resolve().parent == parent and not temporary.is_symlink():
                    shutil.rmtree(temporary)
        browser.close()


if __name__ == "__main__":
    run(sys.argv[1:] or ["skills/contour-to-3d"])
