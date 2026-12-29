<p><a href="https://cap22223.github.io/contour-to-3d-skill/demo/harbor-full.html"><img src="docs/media/preview22/cover-en.jpg" width="100%" alt="Contour to 3D 2.2 RC · Sketch a map and explore it in 3D"></a></p>

<p><b>Contour to 3D</b> is a skill for AI agents. Give your agent a sketch, a terrain map or a place name. It builds an editable 3D scene you can open offline in a browser. No Blender required.</p>

<p align="center"><a href="https://cap22223.github.io/contour-to-3d-skill/demo/harbor-full.html"><b>Harbor demo</b></a> · <a href="https://github.com/CAP22223/contour-to-3d-skill/releases/tag/v2.2.0-rc.1"><b>Try 2.2 RC</b></a> · <a href="INSTALL.md">Stable 2.1</a> · <a href="README.md">中文</a></p>

<h2>One pencil sketch, two independent runs</h2>

<p>Each edition ran in a clean DSH project with <a href="docs/media/preview22/sketch.png">the same AI-simulated pencil drawing</a>. We sent one instruction in Chinese, translated below.</p>

<blockquote>Turn this drawing into a rotatable 3D scene. Keep the waterways, roads and main buildings, and give me a webpage I can open directly.</blockquote>

<table>
<tr>
<td valign="top" width="50%"><a href="https://cap22223.github.io/contour-to-3d-skill/demo/harbor-lite.html"><img src="docs/media/preview22/lite.webp" width="100%" alt="Orbiting the lighthouse and church"><br><b>Lite · Orbit the harbor ↗</b></a><br>Drag to find the lighthouse and six sailboats.</td>
<td valign="top" width="50%"><a href="https://cap22223.github.io/contour-to-3d-skill/demo/harbor-full.html"><img src="docs/media/preview22/full.webp" width="100%" alt="Following the walking route over the bridge"><br><b>Full · Follow the visitor ↗</b></a><br>Play the route past the church and across the bridge to the castle.</td>
</tr>
</table>

<p>Both editions picked up the church, castle, lighthouse and six sailboats. They turned the dashed line into a walking route. Select either animation to open the original output.</p>

<details>
<summary><b>Run notes</b> · Lite 57.65 s · Full 43.43 s</summary>
<p>One run per edition, timed from request to final reply, excluding installation. No manual calibration or model edits. Full corrected a grouping error on its own. Camera work and playback speed were adjusted for the clips.</p>
<p>Some houses were missed and a few roads shifted. In the original Full output the water under the bridge is interrupted. This package fixes that sampling issue, verified by replaying the same inputs. <a href="docs/PREVIEW-2.2.md">Test and install notes (Chinese)</a></p>
</details>

<h2>Try 2.2</h2>

<p>Both Windows x64 downloads include offline lessons and printable worksheets. Extract the entire ZIP and open <code>00-先打开我.html</code> to explore. To build your own scenes, use the project-specific command in <code>安装说明.txt</code>.</p>
<table>
<tr><th>Download</th><th>Use</th><th>Size</th></tr>
<tr><td><a href="https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.2.0-rc.1/Contour-to-3D-2.2-Lite-Win64.zip"><b>Lite</b></a></td><td>Sketches, classroom presentations and routes. Offline install.</td><td>5.20 MiB</td></tr>
<tr><td><a href="https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.2.0-rc.1/Contour-to-3D-2.2-Full-Win64.zip"><b>Full</b></a></td><td>Adds the terrain workbench and terrain models. First setup requires about 32 MB of additional components.</td><td>122.85 MiB</td></tr>
</table>

<p><a href="https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.2.0-rc.1/SHA256SUMS.txt">Checksums</a> · <a href="https://github.com/CAP22223/contour-to-3d-skill/releases/tag/v2.1.0">Stable 2.1</a>. Sending the repository URL to DSH still installs 2.1 by default.</p>

<h2>Try a classroom exercise</h2>

<p>Exchange drawings with a classmate and see if they can choose a campsite or find an entrance using your design. Both exercises use prepared inputs.</p>

<table>
<tr>
<td valign="top" width="50%"><a href="https://cap22223.github.io/contour-to-3d-skill/demo/ridge.html"><img src="docs/media/preview22/ridge.jpg" width="100%" alt="Buildings below a hillside"><br><b>Camp · Compare slopes ↗</b></a><br>Start with the <a href="docs/media/preview22/camp-plan.png">contour drawing</a>. Tilt the model to compare both slopes.</td>
<td valign="top" width="50%"><a href="https://cap22223.github.io/contour-to-3d-skill/demo/market.html"><img src="docs/media/preview22/market.jpg" width="100%" alt="The gate after it was moved ashore"><br><b>Market · Move a gate ↗</b></a><br>The gate falls on water in the drawing. Place it beside the path and <a href="https://cap22223.github.io/contour-to-3d-skill/demo/market-gate.html">compare your result</a>.</td>
</tr>
</table>

<h2>Explore real places</h2>

<p>Explore <a href="https://cap22223.github.io/contour-to-3d-skill/westminster.html">Westminster</a> or <a href="https://cap22223.github.io/contour-to-3d-skill/florence.html">Florence</a>. Select landmarks, import models, measure distances or compare arrival times on a shared timeline.</p>

<details>
<summary><b>Four more demos</b> · footprints, landmarks, measurement and imported models</summary>

<table>
  <tr>
    <td width="50%" align="center"><a href="docs/media/footprints.webp"><img src="docs/media/footprints.webp" width="100%" alt="From mapped road centerlines and building footprints to a 3D view of Westminster"></a><br><b>Detect roads and building footprints</b></td>
    <td width="50%" align="center"><a href="docs/media/landmark-detail.webp"><img src="docs/media/landmark-detail.webp" width="100%" alt="Select a district in Florence and refine the cathedral and nearby landmarks in the lightweight workbench"></a><br><b>Select an area to refine landmarks</b></td>
  </tr>
  <tr>
    <td width="50%" align="center"><a href="docs/media/map-tools.webp"><img src="docs/media/map-tools.webp" width="100%" alt="Mark a site, circle a building and measure a straight line along Westminster Bridge"></a><br><b>Drop pins, draw and measure live</b></td>
    <td width="50%" align="center"><a href="docs/media/model-library.webp"><img src="docs/media/model-library.webp" width="100%" alt="Switch between five built-in vehicles, then import and rotate a GLB model of a London bus"></a><br><b>Switch models and import your own</b></td>
  </tr>
</table>

<sub>Map detail depends on local data. <a href="https://www.openstreetmap.org/copyright">© OpenStreetMap contributors</a></sub>
</details>

<p><a href="docs/GUIDE.en.md">Guide</a> · <a href="CHANGELOG.md">Changes</a> · <a href="viewer/README.md">Development</a> · <a href="docs/SOURCES.md">Sources</a> · <a href="LICENSE">Apache 2.0</a> · <a href="RIGHTS.md">Brand and weights</a></p>
