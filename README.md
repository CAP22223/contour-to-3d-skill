<p align="center"><img src="docs/media/icon.png" width="76" alt=""></p>
<h1 align="center">Contour to 3D 2.0</h1>
<p align="center">给 Agent 一个地名或一张地图，生成能离线打开的 3D 网页。框选地标建模，测量距离，规划多条路线。</p>
<p align="center"><a href="#安装与下载">安装与下载</a>　·　<a href="https://cap22223.github.io/contour-to-3d-skill/"><b>旋转圣托里尼</b></a>　·　<a href="https://cap22223.github.io/contour-to-3d-skill/florence.html"><b>探索佛罗伦萨</b></a>　·　<a href="README.en.md">English</a></p>

<p align="center"><a href="https://cap22223.github.io/contour-to-3d-skill/"><img src="docs/media/showcase.webp" width="640" alt="旋转圣托里尼三维地形，查看跟随视角移动的地名"></a></p>

### 安装与下载

把下面两行发给 DSH，默认给当前用户安装两个版本。Windows x64，无需另装 Python 或 Blender。

```text
帮我安装
https://github.com/CAP22223/contour-to-3d-skill
```

| 手动下载 | 适合用途 | 大小 |
| --- | --- | ---: |
| [**轻量版**](https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.0.0/contour-to-3d-lite-Win64.zip) | 日常建图、地标建模、路线演示 | 2.14 MiB |
| [**完整版**](https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.0.0/contour-to-3d-Win64.zip) | 另含冰雪、水域等复杂地形辅助识别 | 117.61 MiB |

已装 1.0 请先[备份旧版](INSTALL.md#从旧版升级)。实时控制需要连接本机 Agent，打开已有网页可直接浏览和测距。

### 功能演示

<table>
  <tr>
    <td width="50%" align="center"><a href="docs/media/city-layers.webp"><img src="docs/media/city-layers.webp" width="100%" alt="科尔马的地表、道路和建筑轮廓组合成三维街区"></a><br><b>地形、道路与建筑分层示意</b></td>
    <td width="50%" align="center"><a href="docs/media/landmarks.webp"><img src="docs/media/landmarks.webp" width="100%" alt="在佛罗伦萨框选街区，生成圣母百花大教堂等 11 处地标"></a><br><b>框选生成 11 处地标</b></td>
  </tr>
  <tr>
    <td width="50%" align="center"><a href="docs/media/distance.webp"><img src="docs/media/distance.webp" width="100%" alt="移动鼠标时，地图连线上的距离随终点实时更新"></a><br><b>两点实时测距</b></td>
    <td width="50%" align="center"><a href="docs/media/mobility.webp"><img src="docs/media/mobility.webp" width="100%" alt="圣托里尼的车辆、船只和飞机沿各自的路线行进"></a><br><b>车、船和飞机同步行进</b></td>
  </tr>
</table>

<sub>动图经过剪辑，分层动画用于说明建图过程。</sub>

[使用指南](docs/GUIDE.md) · [更新记录](CHANGELOG.md) · [来源](docs/SOURCES.md) · [Apache 2.0](LICENSE) · [品牌与权重](RIGHTS.md)
