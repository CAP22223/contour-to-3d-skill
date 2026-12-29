<p><a href="https://cap22223.github.io/contour-to-3d-skill/demo/harbor-full.html"><img src="docs/media/preview22/cover-zh.jpg" width="100%" alt="Contour to 3D 2.2 RC · 从手绘草图到三维沙盘"></a></p>

<p><b>Contour to 3D</b> 是一款 AI Agent Skill。给 Agent 一张手绘草图、地形图或一个地名，就能生成可离线打开的三维沙盘。你可以旋转视角、移动建筑、演示游览路线，无需安装 Blender。</p>

<p align="center"><a href="https://cap22223.github.io/contour-to-3d-skill/demo/harbor-full.html"><b>港口演示</b></a> · <a href="https://github.com/CAP22223/contour-to-3d-skill/releases/tag/v2.2.0-rc.1"><b>试用 2.2 RC</b></a> · <a href="INSTALL.md">2.1 正式版</a> · <a href="README.en.md">English</a></p>

<h2>一张铅笔草图，两次独立生成</h2>

<p>轻量版和完整版各用一个空项目。我们给 DSH 同一张<a href="docs/media/preview22/sketch.png">由 AI 模拟的铅笔草图</a>，只发了一句话。</p>

<blockquote>请把这张图做成能旋转展示的三维沙盘，保留原图的水系、道路和主要建筑，给我能直接打开的网页。</blockquote>

<table>
<tr>
<td valign="top" width="50%"><a href="https://cap22223.github.io/contour-to-3d-skill/demo/harbor-lite.html"><img src="docs/media/preview22/lite.webp" width="100%" alt="镜头沿港湾转向灯塔和教堂"><br><b>轻量版 · 环绕港湾 ↗</b></a><br>拖动沙盘，沿海岸找到灯塔和六艘帆船。</td>
<td valign="top" width="50%"><a href="https://cap22223.github.io/contour-to-3d-skill/demo/harbor-full.html"><img src="docs/media/preview22/full.webp" width="100%" alt="沿沙盘中的步行线过桥到城堡"><br><b>完整版 · 跟着游客过桥 ↗</b></a><br>播放路线，看游客从灯塔出发，经过教堂走向城堡。</td>
</tr>
</table>

<p>两版都找到了教堂、城堡、灯塔和六艘帆船，也把红色虚线变成了可播放的步行路线。点动图就能打开当时生成的网页。</p>

<details>
<summary><b>实测记录</b>　轻量版 57.65 秒，完整版 43.43 秒</summary>
<p>草图由 AI 模拟铅笔手绘。两个项目各测一次，没有提前标定，也没有人工补模型。计时从发送指令到收到最终回复，不含安装。完整版自行修正了一次分组参数。镜头和播放速度为演示调整。</p>
<p>这次仍有小屋漏建和沿岸道路偏移。完整版盲测中桥下有一段水面断开，这里保留原始网页。预发行包已修正采样问题，用原参数回放时河港连通。<a href="docs/PREVIEW-2.2.md">查看测试记录和安装步骤</a></p>
</details>

<h2>试用 2.2</h2>

<p>两个版本都带课堂案例和可打印任务单。只想体验，完整解压后双击 <code>00-先打开我.html</code>。用自己的图制作时，按包内的 <code>安装说明.txt</code> 安装到一个新项目。</p>

<table>
<tr><th>Windows x64</th><th>适合用途</th><th>下载大小</th></tr>
<tr><td><a href="https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.2.0-rc.1/Contour-to-3D-2.2-Lite-Win64.zip"><b>轻量版</b></a></td><td>手绘设计、课堂展示、路线演示。可离线安装。</td><td>5.20 MiB</td></tr>
<tr><td><a href="https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.2.0-rc.1/Contour-to-3D-2.2-Full-Win64.zip"><b>完整版</b></a></td><td>另含地形工坊和复杂地形处理模型。首次安装另需约 32 MB 组件。</td><td>122.85 MiB</td></tr>
</table>

<p><a href="docs/PREVIEW-2.2.md">安装与试用指南</a> · <a href="https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.2.0-rc.1/SHA256SUMS.txt">文件校验</a> · <a href="https://github.com/CAP22223/contour-to-3d-skill/releases/tag/v2.1.0">2.1 正式版</a>。直接把仓库地址发给 DSH，默认仍安装 2.1。</p>

<h2>把沙盘带进课堂</h2>

<p>把图纸交给同桌，看看对方能否按你的设计找到入口、选出营地。下面两份随包练习使用预先整理的教学参数。</p>

<table>
<tr>
<td valign="top" width="50%"><a href="https://cap22223.github.io/contour-to-3d-skill/demo/ridge.html"><img src="docs/media/preview22/ridge.jpg" width="100%" alt="松岭研学营的山坡与建筑"><br><b>松岭研学营 · 等高线与选址 ↗</b></a><br>先看<a href="docs/media/preview22/camp-plan.png">等高线图</a>，再把沙盘转到侧面，比较营地两侧的坡度。</td>
<td valign="top" width="50%"><a href="https://cap22223.github.io/contour-to-3d-skill/demo/market.html"><img src="docs/media/preview22/market.jpg" width="100%" alt="河湾集市入口移到岸上的参考结果"><br><b>河湾集市 · 修改入口 ↗</b></a><br>原图的门压在水面上。试着把门放到小路旁，再看<a href="https://cap22223.github.io/contour-to-3d-skill/demo/market-gate.html">图中的补放结果</a>。</td>
</tr>
</table>

<h2>用真实地图做演示</h2>

<p>从<a href="https://cap22223.github.io/contour-to-3d-skill/westminster.html">伦敦威斯敏斯特</a>到<a href="https://cap22223.github.io/contour-to-3d-skill/florence.html">佛罗伦萨旧城</a>，可以框选地标让 Agent 细化，在网页里导入模型、测距、画路线，用时间轴比较多条路线的到达时间。</p>

<details>
<summary><b>展开四段操作演示</b>　建筑轮廓、地标建模、测距与模型导入</summary>

<table>
  <tr>
    <td width="50%" align="center"><a href="docs/media/footprints.webp"><img src="docs/media/footprints.webp" width="100%" alt="伦敦街区的道路中心线与建筑轮廓，俯视到三维近景"></a><br><b>自动识别道路与建筑轮廓</b></td>
    <td width="50%" align="center"><a href="docs/media/landmark-detail.webp"><img src="docs/media/landmark-detail.webp" width="100%" alt="框选佛罗伦萨街区，轻量工作台细化圣母百花大教堂等地标"></a><br><b>框选区域，快速精细建模</b></td>
  </tr>
  <tr>
    <td width="50%" align="center"><a href="docs/media/map-tools.webp"><img src="docs/media/map-tools.webp" width="100%" alt="在伦敦街区插旗、圈画重点，沿威斯敏斯特桥拖动终点查看直线距离"></a><br><b>地图测绘 · 标点、圈画、实时测距</b></td>
    <td width="50%" align="center"><a href="docs/media/model-library.webp"><img src="docs/media/model-library.webp" width="100%" alt="切换五款车船飞机模型，导入伦敦双层巴士 GLB 文件并旋转预览"></a><br><b>多模型自由切换与导入</b></td>
  </tr>
</table>

<sub>地图细节取决于当地数据。<a href="https://www.openstreetmap.org/copyright">© OpenStreetMap contributors</a></sub>
</details>

<p><a href="docs/GUIDE.md">使用指南</a> · <a href="CHANGELOG.md">更新记录</a> · <a href="viewer/README.md">开发与测试</a> · <a href="docs/SOURCES.md">来源</a> · <a href="LICENSE">Apache 2.0</a> · <a href="RIGHTS.md">品牌与权重</a></p>
