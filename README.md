<p align="center"><img src="docs/media/icon.png" width="76" alt=""></p>
<h1 align="center">Contour to 3D 2.1</h1>
<p align="center">给 Agent 一个地名或一张地图，生成能离线打开的 3D 网页。框选地标建模，测量距离，规划多条路线。</p>
<p align="center"><a href="#安装与下载">安装与下载</a>　·　<a href="https://cap22223.github.io/contour-to-3d-skill/westminster.html"><b>旋转伦敦街区</b></a>　·　<a href="https://cap22223.github.io/contour-to-3d-skill/florence.html"><b>探索佛罗伦萨</b></a>　·　<a href="README.en.md">English</a></p>

<p align="center"><a href="https://cap22223.github.io/contour-to-3d-skill/westminster.html"><img src="docs/media/westminster.webp" width="800" alt="环绕伦敦大本钟，查看威斯敏斯特街区的 9 处细化地标"></a></p>

### 安装与下载

把下面两行发给 DSH，默认给当前用户安装两个版本。Windows x64，无需另装 Python 或 Blender。

```text
帮我安装
https://github.com/CAP22223/contour-to-3d-skill
```

| 手动下载 | 适合用途 | 大小 |
| --- | --- | ---: |
| [**轻量版**](https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.1.0/contour-to-3d-lite-Win64.zip) | 日常建图、地标建模、路线演示 | 2.14 MiB |
| [**完整版**](https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.1.0/contour-to-3d-Win64.zip) | 另含冰雪、水域等复杂地形辅助识别 | 117.72 MiB |

已装 1.0 请先[备份旧版](INSTALL.md#从旧版升级)。实时控制需要连接本机 Agent，打开已有网页可直接浏览和测距。

### 功能演示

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

<sub>动图经过剪辑。道路、建筑轮廓与地标细节取决于当地地图数据。 <a href="https://www.openstreetmap.org/copyright">© OpenStreetMap contributors</a></sub>

[使用指南](docs/GUIDE.md) · [更新记录](CHANGELOG.md) · [开发与测试](viewer/README.md) · [来源](docs/SOURCES.md) · [Apache 2.0](LICENSE) · [品牌与权重](RIGHTS.md)
