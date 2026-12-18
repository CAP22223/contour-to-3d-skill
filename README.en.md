<p align="center"><img src="docs/media/icon.png" width="76" alt=""></p>
<h1 align="center">Contour to 3D 2.1</h1>
<p align="center">Give your agent a place name or a map. Get an offline 3D webpage, model landmarks in a selected area, measure distances and plan routes.</p>
<p align="center"><a href="#install-and-download">Install &amp; download</a> · <a href="https://cap22223.github.io/contour-to-3d-skill/westminster.html"><b>Explore Westminster</b></a> · <a href="https://cap22223.github.io/contour-to-3d-skill/florence.html"><b>Explore Florence</b></a> · <a href="README.md">简体中文</a></p>

<p align="center"><a href="https://cap22223.github.io/contour-to-3d-skill/westminster.html"><img src="docs/media/westminster.webp" width="800" alt="Orbit Big Ben and explore nine detailed landmarks in Westminster, London"></a></p>

### Install and download

Send these two lines to DSH to install both editions for the current user on Windows x64. No separate Python or Blender installation is needed.

```text
Install this
https://github.com/CAP22223/contour-to-3d-skill
```

| Manual download | Best for | Size |
| --- | --- | ---: |
| [**Lite**](https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.1.0/contour-to-3d-lite-Win64.zip) | Maps, landmark models and route demos | 2.14 MiB |
| [**Full**](https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.1.0/contour-to-3d-Win64.zip) | Also includes ice and water analysis | 117.72 MiB |

Upgrading from 1.0? [Back up the old skill folders first](INSTALL.md#从旧版升级). Live control requires a local agent connection. Browsing and measuring work directly in the exported page.

### Feature demos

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

<sub>Previews are edited. Footprints and landmark detail depend on available map data. <a href="https://www.openstreetmap.org/copyright">© OpenStreetMap contributors</a></sub>

[Guide](docs/GUIDE.en.md) · [Changes](CHANGELOG.md) · [Build & test](viewer/README.md) · [Sources](docs/SOURCES.md) · [Apache 2.0](LICENSE) · [Brand and model weights](RIGHTS.md)
