[简体中文](README.md) · **English**

# Contour to 3D

Turn calibrated contours or an elevation grid into a portable 3D scene. An agent reads the skill, checks elevations and place names, then runs the local builder. Take the resulting **single HTML file** to a presentation, or use the textured GLB in a 3D editor.

![Santorini with five anchored place names](docs/media/showcase.jpg)

*Santorini, Greece. The preview uses registered imagery and elevation, with 4.35× vertical exaggeration. See [credits and data sources](docs/SOURCES.md).*

## Try a real scene

Download [docs/index.html](docs/index.html) and open it in a recent browser. If GitHub displays the HTML source, select **Download raw file**. The demo works offline. The default white viewer keeps place names in side callouts. Select a place name, orbit the caldera, then press **R** to reset. A [small synthetic island](docs/water.html) tests two independent water levels.

## Pick an edition

- **Lite on Windows x64**. Use the complete [skills/contour-to-3d-lite](skills/contour-to-3d-lite) directory or the Lite ZIP from Releases. It includes the native Windows engine. [Build from source](skills/contour-to-3d-lite/src/BUILD.md) if preferred.
- **Full on Windows x64**. Use the full ZIP from Releases for its bundled runtime and additional surface models. Neither Windows distribution requires a separate Python or Blender installation.
- **Python source**. Use [skills/contour-to-3d](skills/contour-to-3d). Install the core requirements for geometry. Install ONNX Runtime separately for the optional neural models.

Keep the whole skill directory together. Give your agent access to a writable local workspace and ask it to read the matching `SKILL.md`. The client needs to be able to run local tools. Installation and discovery vary by client.

> Read contour-to-3d-lite/SKILL.md. Build the supplied examples/water/project.json in a new folder. Preserve the three place names and both water levels. Return the offline HTML and explain how to rotate, pan, zoom and reset. Tell me which checks you actually ran.

From the extracted Windows skill directory you can also run

```powershell
.\terrain.exe build .\examples\water\project.json -o .\output\island
```

## Controls

Drag horizontally to orbit through 360°. The near edge follows your hand. Drag down for a more overhead view or up for a lower view, from 7° to 90°. Shift-drag or right-drag to pan. Scroll up to zoom in and down to zoom out. Orbit, tilt and automatic rotation preserve the current zoom. Select a label to centre it without zooming, then select it again to return. **M** switches flat and 3D views. **R** resets the view.

## Data requirements

Use a DEM aligned to the image, or supply contours with verified elevations, units and map extent. Anchor labels on features. Unlabelled terrain, hidden peaks and unsigned water levels require independent evidence. Project reports describe interpolation and other limitations. The GLB does not include the HTML overlays.

See the [project format](skills/contour-to-3d/references/format.md), [test notes](docs/TESTS.md), [evaluation scope](skills/contour-to-3d/references/season.md) and [credits](docs/SOURCES.md). Intended for presentation and preliminary modelling.

## License and branding

Original code and skill instructions are licensed under [Apache 2.0](LICENSE). See [RIGHTS.md](RIGHTS.md) for separate terms covering branding, weights, imagery and data. Retain the [NOTICE](NOTICE) and applicable third-party credits when redistributing.
