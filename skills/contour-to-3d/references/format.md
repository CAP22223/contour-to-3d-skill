# 项目格式 / Project format

Use UTF-8 JSON. Paths are relative to the project folder and stay inside it. Use north-up rectangular crops that cover exactly the same extent. Pixel coordinates start at (0,0), the upper-left pixel centre. X increases right, Y increases down. Apply EXIF orientation before locating features. The tool does not georeference, reproject, or read CRS metadata.

## 原图与高程 / DEM with map

    {
      "title":"岛屿示例", "texture":"map.png", "dem":"dem.npy",
      "size_m":[9000,7500], "style":0,
      "labels":[{"name":"示例镇","local":"Town","xy":[313,225]}],
      "water":[{"kind":"sea","mask":"sea.png","level_m":0},
               {"kind":"lake","mask":"lake.png","level_m":168}],
      "sources":[{"label":"Data provider","url":"https://example.org/"}]
    }

Replace all example values. Record actual public URLs for maps, heights, water and names. Credits travel in HTML, GLB and JSON. Never include secrets. size_m gives the ground width and depth between outer pixel centres in metres. Use verified scales or a local metric projection.

Choose exactly one of dem, lines or raster. texture is optional for DEM or lines. Use pixels [width,height] when omitting texture. DEM dimensions are the default. The viewer caps original imagery at 2400 px on the longer edge and adds shading in 3D. Flat mode removes shading.

dem accepts a 2D NPY, CSV without header, single-band TIFF via tifffile or grayscale integer PNG. Some compressed TIFFs need imagecodecs or preprocessing. Never use RGB map brightness as height. Set nodata in raw units before applying height_scale and height_offset_m. Missing heights outside water stop processing unless fill is explicitly "nearest".

## 等高线 / Contours

    {
      "texture":"map.png", "size_m":[4800,4800],
      "raster":{"color":"#885228","tolerance":12,
                "seeds":[[450,240,30],[420,240,60],[390,240,90]]},
      "points":[[240,240,240]]
    }

Use pick to sample ink with a right-click, enter the known elevation, then click each curve. Inspect the highlighted component. Save JSON next to the original. Use raster.file for a separate cleaned layer aligned with texture. Each RGB channel must be within tolerance (0–100). A seed snaps to the closest matching pixel within an 11 × 11 window. Trace each 8-connected segment separately. Text gaps may split curves. Separate touching levels. points are independent [x,y,height_m] controls. The highest contour alone cannot determine the summit.

For GeoJSON replace raster with "lines":"lines.geojson" and "space":"pixels" or supply bounds [west,south,east,north] in the source coordinate system. Bounds are a linear transform only. Use LineString or MultiLineString in a FeatureCollection. Set field to a numeric elevation attribute (default elevation) or give each line a constant Z.

Triangulation is piecewise linear in metres. Outside the convex hull the closest sample is extended. This can produce flat summits and edge artifacts. The control residual tests resampling at known controls before water flattening. Verify with independent checkpoints to assess real accuracy.

## 地名旁注 / Place names

Use labels as an ordered list or set "labels":"labels.json". The separate file must contain {"labels":[{"name":"示例镇","local":"Town","xy":[313,225]}]}. Choose 地名旁注 in the picker, set the display name and optional original spelling, click the actual feature, and use 导出地名. A model with vision or a human must verify names. There is no OCR. Start with four to six important landmarks. Place the most important first. The viewer sorts side callouts and limits visible names on small screens. All names remain in the info panel. Lines point to projected locations, even behind other hills. Check in flat view. Labels and controls belong to the HTML only.

## 水域 / Water

Use one white-on-black PNG per level and water type. Values above 127 are wet. Masks must match the reference image, leave islands black and never overlap. Use sea or lake. Only short, separately levelled river reaches can be approximated. Set sea to zero only when compatible with the datum.

    python scripts/terrain.py water map.png --seed 15 40 --seed 257 188 --tolerance 4 -o sea.png
    python scripts/terrain.py water height.npy --numeric --seed 0 0 --tolerance 0 -o sea.png

Each seed selects a 4-connected component using similar RGB or raw numeric samples. Seed coordinates refer to that file. Verify the candidate mask for holes or leakage. Roads, labels and shoreline shadows can cause gaps. Prefer verified water polygons when available. Never group all negative values as sea. Water boundaries also constrain contour interpolation. Recheck small islands at output resolution. No bathymetry is inferred.

## Display and outputs

In this local HD experiment, native_grid=true uses the DEM sample dimensions directly (max 1,200,000 samples and 2,400 px per side). Set only for DEM input. Otherwise resolution 32–241 controls the longest mesh side. Try 100–145 on slower devices. style 0 original, 1 relief, 2 derived contours. Missing original defaults to relief. palette alpine, volcanic, island or desert. interval_m sets a positive derived contour interval. tilt 8–90 degrees from horizontal, azimuth in degrees, exaggeration 0.25–12 in the viewer only. The ruler indicates horizontal scale across the screen.

Open index.html in a recent browser without a server. Use ?lite=1 for the software renderer. Drag to orbit, Shift-drag to pan, scroll to zoom. Click a callout to focus, again to return. M toggles flat view, R resets. terrain.glb is in metres (+X east, +Y height, +Z south), with a decorative base. height.npy stores the display grid including water, without georeferencing. report.json records hashes, elevation ranges, grid, sources and diagnostics. Keep the source project for rebuilding.
