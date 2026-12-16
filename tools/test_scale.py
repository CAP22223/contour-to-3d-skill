"""Check the rendered ground markers and the scale bar during an offline orbit."""
import math
import os
from pathlib import Path
import sys

from playwright.sync_api import sync_playwright


def sample(page):
    return page.evaluate("""async () => {
      await new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)));
      const dist = document.querySelector('#distance').textContent;
      const width = parseFloat(document.querySelector('#ruler').style.width);
      const points = [...document.querySelectorAll('svg circle[cx]')];
      return [width * (dist.includes('km') ? 1 : 1000) / parseFloat(dist),
              points.map(p => +p.getAttribute('cx')),
              document.querySelector('#readout').innerText];
    }""")


def verify(page, path):
    page.goto(path.resolve().as_uri())
    page.wait_for_selector("#pins button:visible")
    page.wait_for_function("document.querySelector('#readout').innerText.includes('方位')")
    base, markers, pose = sample(page)
    assert base > 0 and len(markers) >= 2
    values = []
    previous = 0
    for angle in range(0, 361, 15):
        distance = round(angle / .35)
        if distance:
            page.mouse.move(705, 424)
            page.mouse.down()
            page.mouse.move(705 + distance - previous, 424)
            page.mouse.up()
        previous = distance
        scale, xs, view = sample(page)
        assert abs(scale / base - 1) < .0001, (angle, scale, base)
        assert len(xs) == len(markers)
        values.append((math.radians(distance * .35), xs[0] - xs[1]))
    # For a rigid orthographic orbit, the horizontal separation of two markers
    # is a linear combination of cos and sin, independent of their elevations.
    a = values[0][1]
    theta, quarter = values[6]
    b = (quarter - a * math.cos(theta)) / math.sin(theta)
    assert math.hypot(a, b) > 2, "Use a scene with two distinct ground markers"
    drift = max(abs(x - a * math.cos(t) - b * math.sin(t)) for t, x in values)
    assert drift < .25, (drift, pose, view)
    page.mouse.move(703, 415)
    page.mouse.wheel(0, -194)
    page.wait_for_timeout(250)
    zoom = sample(page)[0]
    assert zoom > base * 1.1
    page.locator("#pins button:visible").first.click()
    assert abs(sample(page)[0] / zoom - 1) < .0001
    page.locator("#pins button:visible").first.click()
    for _ in range(2):
        page.locator("#morph").click()
        page.wait_for_timeout(1050)
        assert abs(sample(page)[0] / zoom - 1) < .0001
    start = sample(page)[2]
    page.locator("#spin").click()
    page.wait_for_timeout(700)
    page.locator("#spin").click()
    final, _, rotated = sample(page)
    assert rotated != start and abs(final / zoom - 1) < .0001
    page.locator("#reset").click()
    assert abs(sample(page)[0] / base - 1) < .0001
    print(path, pose, f"{len(values)} views, {base:.5f} px/km, "
          f"max marker error {drift:.5f} px, wheel {zoom/base:.3f}x", flush=True)


def run(paths):
    with sync_playwright() as playwright:
        for flag in ["--enable-unsafe-swiftshader", "--disable-webgl"]:
            browser = playwright.chromium.launch(channel=os.getenv("TEST_CHANNEL", "msedge"),
                                                 args=[flag])
            context = browser.new_context(offline=True, viewport={"width": 1440, "height": 860})
            for file in paths:
                page = context.new_page()
                verify(page, Path(file))
                page.close()
            browser.close()


if __name__ == "__main__":
    run(sys.argv[1:] or ["docs/index.html", "docs/water.html"])
