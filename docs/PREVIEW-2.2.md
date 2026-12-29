<h1>Contour to 3D 2.2 RC1 试用指南</h1>
<p>这是 Windows x64 预发行版。默认安装仍为 <a href="https://github.com/CAP22223/contour-to-3d-skill/releases/tag/v2.1.0">2.1 正式版</a>。试用 2.2 时单独建一个项目，保留原有安装和作品。</p>

<h2>先试一张图</h2>
<p><a href="https://cap22223.github.io/contour-to-3d-skill/demo/harbor-lite.html">环绕港口</a> · <a href="https://cap22223.github.io/contour-to-3d-skill/demo/harbor-full.html">跟着游客过桥</a> · <a href="media/preview22/sketch.png">查看原始草图</a></p>
<p>在网页上拖动旋转，滚轮缩放。打开「播放路线」，对照草图上的虚线，观察游客从灯塔走到城堡的过程。可以隐藏地名，看看哪些建筑仅凭外形就能认出来。</p>

<h2>安装到当前项目</h2>
<ol>
<li>选择<a href="https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.2.0-rc.1/Contour-to-3D-2.2-Lite-Win64.zip">轻量版</a>或<a href="https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.2.0-rc.1/Contour-to-3D-2.2-Full-Win64.zip">完整版</a>，校验<a href="https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.2.0-rc.1/SHA256SUMS.txt">下载文件</a>，将外层 ZIP 完整解压至新目录。保留「安装」目录中的内层 ZIP。</li>
<li>只看课堂案例，直接打开 <code>00-先打开我.html</code>。要制作新作品，在该文件所在目录启动 PowerShell 7，按版别任选下面一条命令。</li>
</ol>
<p><b>轻量版</b>　手绘、路径与展示，适合先试用。</p>
<pre><code>pwsh.exe -NoProfile -File .\安装\install.ps1 -Scope Project -ProjectRoot . -PackageDirectory .\安装 -Edition Lite</code></pre>
<p><b>完整版</b>　首次安装下载 4 份约 32.1 MB 的运行组件。离线准备方法见包内 <code>安装说明.txt</code> 和 <code>安装/runtime-reference.md</code>。</p>
<pre><code>pwsh.exe -NoProfile -File .\安装\install.ps1 -Scope Project -ProjectRoot . -PackageDirectory .\安装 -Edition Full -FetchRuntime</code></pre>
<p>确认出现 <code>Water example passed</code> 和 <code>Installed</code>，在 DSH 打开这个目录并新建会话。用自己的图时请移除姓名、班级等个人信息。生成的 HTML 可能内嵌原图，分享前请一并核对。</p>

<h2>港口盲测记录</h2>
<p>两版在同一台电脑的独立空项目中同时启动，各用一张相同的 AI 模拟手绘图，发一次相同的指令。没有提前标定，也没有人工中途纠正。示例图和动图使用当时的成品，只调整观看角度和演示节奏。</p>
<blockquote>请把这张图做成能旋转展示的三维沙盘，保留原图的水系、道路和主要建筑，给我能直接打开的网页。</blockquote>
<table>
<tr><th>阶段</th><th>轻量版</th><th>完整版</th></tr>
<tr><td>读完图</td><td>7.94 秒</td><td>8.47 秒</td></tr>
<tr><td>首次发出建模指令</td><td>52.24 秒</td><td>34.26 秒</td></tr>
<tr><td>首个校验通过的网页</td><td>54.30 秒</td><td>41.34 秒</td></tr>
<tr><td>收到最终回复</td><td>57.65 秒</td><td>43.43 秒</td></tr>
</table>
<p>表中时间从发送指令开始累计，不含安装和下载。完整版第一次重复填写船宽，DSH 自行修正后生成。单次耗时会随模型、服务响应、设备和图纸复杂度变化。</p>

<h3>保留下来的误差</h3>
<ul>
<li>人工整理的参考场景有 44 个轮廓楼体，两版各生成 32 个。单独放置的模型不计入这一项。</li>
<li>两版各生成 6 艘帆船和 1 条游览路线。部分路缘模糊，沿岸路段可能发生调整。可用「原图平铺」「编辑节点」复核。</li>
<li>完整版原始网页的桥下水面断开。预发行包修正了半像素处的取整。原参数回放时上下游连通，未重做计时。</li>
<li>两版均通过本机离线打开、旋转与缩放测试。老旧教学白板还需实机验证。</li>
</ul>
<p>欢迎在 <a href="https://github.com/CAP22223/contour-to-3d-skill/issues">Issues</a> 中说明所用版别、设备、原图特点和希望改进的地方。请只上传有权公开的素材。</p>
<p><a href="../README.md">回到项目首页</a></p>
