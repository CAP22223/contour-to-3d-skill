# User guide

## Map inputs and landmarks

Both Win64 editions accept a real place with permission to fetch public data, a supplied map with calibrated contours or elevation, and a registered original with permission to enrich it online. Fictional designs use an explicit scale and design heights or a flat plane. Requests for unsupported areas and ambiguous sites require more information. Only the requested area is sent to data services. Online maps use available vector footprints. Heights can be estimates and rendered parts do not equal individual buildings.

Ask your agent to create an offline 3D district around Big Ben, including roads and the Thames. On a connected local page, ask it to position a local OBJ or GLB at the corresponding landmark without resizing. A verified single-building GeoJSON footprint and its source URL can refine placement. Alignment requires a registered map and a compatible footprint. The entrance direction is not inferred. A four-legged arch or tower needs one matching set of four support polygons from the same source feature and separate feet inside those polygons. Live agent control requires the local -Live connection. Manual viewing and editing work offline. Save a copy to retain changes.

### Individual landmarks in the browser
With permission to fetch public data, ask the agent to build a district around a landmark. Add -Detail main for a single landmark, -Detail all for a whole district or omit the argument to prepare a local catalogue. Sources and coverage vary. Roofs, materials, windows and small details are illustrative. To select a smaller area open Tools, choose the landmark selection mode, drag a rectangle and confirm. In a connected workspace, the agent can call tool scope and tool refine revision. This uses the selected anchors, never a text label as a substitute for the footprint. Standalone pages can export a region JSON. Use -Refine page.html -Region area.json -Out copy.html. For a missing catalogue and explicit permission, append -Online system or -Online node. A new file avoids overwriting the source.


[Back to the overview](../README.en.md)

Using DSH on Windows? [Install both editions for your DSH user](../INSTALL.md) to use them across projects, or choose one workspace.

## Try a real scene

[Explore Santorini in 3D](https://cap22223.github.io/contour-to-3d-skill/). Drag to rotate and scroll to zoom. For offline use, [download the HTML](https://github.com/CAP22223/contour-to-3d-skill/releases/latest/download/santorini.html) and open it in your browser. The default white viewer keeps place names in side callouts. Select a place name, orbit the caldera, then press **R** to reset. A [small synthetic island](water.html) tests two independent water levels.

## Pick an edition

- **Lite on Windows x64**. Use the complete [skills/contour-to-3d-lite](../skills/contour-to-3d-lite) directory or the Lite ZIP from Releases. It includes the native Windows engine. [Build from source](../skills/contour-to-3d-lite/src/BUILD.md) if preferred.
- **Full on Windows x64**. Use the full ZIP from Releases for its bundled runtime and additional surface models. Neither Windows distribution requires a separate Python or Blender installation.
- **Python source**. Use [skills/contour-to-3d](../skills/contour-to-3d). Install the core requirements for geometry. Install ONNX Runtime separately for the optional neural models.

Keep the whole skill directory together. Give your agent access to a writable local workspace and ask it to read the matching `SKILL.md`. The client needs to be able to run local tools. Installation and discovery vary by client.

> Read contour-to-3d-lite/SKILL.md. Build the supplied examples/water/project.json in a new folder. Preserve the three place names and both water levels. Return the offline HTML and explain how to rotate, pan, zoom and reset. Tell me which checks you actually ran.

From the extracted Windows skill directory you can also run

```powershell
.\terrain.exe build .\examples\water\project.json -o .\output\island
```

## Working with maps

Open an exported HTML offline. Use Tools to add a marker, import a model or build one. Double-click a model to adjust it. Save a copy to keep changes. Use P to pan and R to reset.

For live commands ask your agent to connect to your trusted local HTML with the installed skill’s `map-check.exe -Live`. The agent can place an object at a named location, reuse an existing model, draw a route and control playback. The agent provider may require a connection. Both Windows packages include the workbench.

Scheduled routes use horizontal distances and the speed you set. Allow extra time for transfers. Only a reviewed road deck permits a ground route across water. The scene does not verify live traffic or navigation restrictions.

## Controls

Drag horizontally to orbit through 360°. The near edge follows your hand. Drag down for a more overhead view or up for a lower view, from 7° to 90°. Shift-drag or right-drag to pan. Scroll up to zoom in and down to zoom out. Orbit, tilt and automatic rotation preserve the current zoom. Select a label to centre it without zooming, then select it again to return. **M** switches flat and 3D views. **R** resets the view.

## Data requirements

Use a DEM aligned to the image, or supply contours with verified elevations, units and map extent. Anchor labels on features. Unlabelled terrain, hidden peaks and unsigned water levels require independent evidence. Project reports describe interpolation and other limitations. The GLB does not include the HTML overlays.

See the [project format](../skills/contour-to-3d/references/format.md), [test notes](TESTS.md), [evaluation scope](../skills/contour-to-3d/references/season.md) and [credits](SOURCES.md). Intended for presentation and preliminary modelling.

## License and branding

Original code and skill instructions are licensed under [Apache 2.0](../LICENSE). See [RIGHTS.md](../RIGHTS.md) for separate terms covering branding, weights, imagery and data. Retain the [NOTICE](../NOTICE) and applicable third-party credits when redistributing.

## Update buildings on a connected map

Have the agent open a trusted local HTML file in live mode. A file opened by double-clicking is still an offline viewer. Save any edits before opening a connected copy.

> Keep this page, camera, markers, models and routes. Replace automatic buildings from the reviewed update to this project. Save a new copy once the page acknowledges it.

This requires a current controller and a page with liveBuildings support. Keep the base image, elevation, water, roads, extent and coordinates identical. Use a new page for changes to those layers.

Prefer co-registered, sourced building polygons. Original Plan IGN v2 colour maps near 0.74 m/px can be checked for likely roof areas and divisions between neighbours. In roof-sections.png, white denotes non-roof, grey is unresolved and separate colours mark provisional roof sections. Review them against reliable vectors before building any 3D scene. No heights or counts are inferred. See [map input requirements](../skills/contour-to-3d-lite/multi-map.md).

## Measure distance

Choose **工具 → 测量距离**. Right-click a starting point, move the pointer and right-click again to finish. Right-click for another measurement or press Esc to exit. Distances use the map’s horizontal scale, without slope or road detours.
