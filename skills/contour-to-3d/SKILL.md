---
name: contour-to-3d
description: Convert contour map scans, georeferenced contour lines or aligned elevation grids to a rotatable offline 3D terrain and textured GLB. 用于等高线图、地形图、原图贴地、可旋转地形、雪山与冰川、河流识别、海岛与湖泊水面、地名旁注和三维地图演示。
---

# Contour to 3D

Work from this skill's directory. Use Python 3.10+ and install requirements.txt in an isolated environment if necessary. Keep private inputs and results in a separate user project. Do not publish data.

## Inspect the map

1. Check map extent, north, scale, elevation units and datum, edge crop, legend, contours, water and readable names. Use a north-up rectangular crop. All sources must cover the same extent. Rectify photo perspective and reproject externally when required.
2. Prefer an aligned single-band DEM paired with the original map as texture. Otherwise use attributed GeoJSON lines. For a clean line image, trace each calibrated curve. Never interpret brightness or printed text as height. Without scale or calibrated levels, ask for the missing evidence or offer the picker. Never invent elevations, island names, coastlines or water levels.
3. Read the principal place names from the original. For each verified place, preserve the source spelling in local, display an accurate name in name, and anchor xy on the **feature or symbol**, not the text. Order by importance. Use labels in project JSON or export labels.json from the picker. Check for both major islands, lake islands and smaller inhabited places. Zoom in or mark illegible names for review outside the map.
4. Classify distinct sea and lake levels with separate masks. Inspect seams and land holes. Use shoreline pixels as controls in contour mode. Keep low dry land, gaps and bathymetry separate.

5. For snow, glaciers and rivers, first read [host review](references/host-review.md) and [surface layers](references/surface.md). Inspect the source map yourself, mark likely targets and look-alike negatives using scripts/review.py, then verify the output. If working without vision, label the method honestly. Prefer aligned land cover or verified masks. Use the built-in classifier only for labelled candidates. Keep river heights variable. For detailed DEM displays, use native_grid=true when feasible.

6. For multi-terrain segmentation, ice checks, rivers, lakes, coasts or salt flats, read [context and satellite options](references/context.md). Use the host to identify the physical feature and check the legend before interpreting a binary mask. For a new aligned map use engine=auto if ONNX Runtime is installed. Retain forest as a cross-check or fallback when ONNX Runtime is unavailable. Cite optical and radar bands if used. Never treat a classification raster as prediction input. Flag low-relief snow, salt flats and map-edge-only water for review. Keep the mask provisional until checked. Do not claim 90% general accuracy.

7. For new snow or water requests read [ice and water modes](references/ice.md). Prefer engine=auto when ONNX Runtime is installed. Record both the requested and the selected engine, missing inputs, and uncertain borders. Use the map and elevation branch for missing observations. Never interpret salt pans or broad high plateaus as evidence of snow by elevation alone. Always distinguish the six frozen blind scenes from a retrospective rerun.

8. For seasonal snow recognition, read [regional and cross-area evaluation](references/season.md). With aligned annual and seasonal data choose auto for new areas. Regional mode uses training targets from the prior year on the same landscapes. Report the mode, historical supervision and data availability, and never present that score as a blind new-area result. Input observations must be real, co-registered, and free of classification masks. Keep permanent water on its original branch.

## Run

    python scripts/terrain.py pick "path/map.png"
    python scripts/terrain.py water "path/map.png" --seed 5 9 --tolerance 5 -o "path/sea.png"
    python scripts/terrain.py build "path/project.json" -o "path/result"

Pick writes an offline .pick.html beside the image. Click to calibrate contour heights or labels. Save any exported JSON beside the input. Water is optional. It creates a **candidate** mask from a known water seed. Check it before declaring a level. Use a dedicated output folder. See [project format](references/format.md) for all modes and quality checks.

Run this exact smoke test from the skill directory for a small synthetic contour image.

    python scripts/terrain.py build examples/cone/raster.json -o output

## 离线网页操作与验收 · Offline controls

默认采用白色界面、深色标题、蓝色控件和带引线的地名卡片。沿用内置模板和输入项目的地图配色，除非用户另有要求。从当前 Skill 目录调用随包的建模工具，输出到新目录。交付时用用户的语言简述旋转、平移、缩放、地名聚焦和复位，并给出可打开的 `index.html` 路径。地名和交互在 HTML 中，单独打开 GLB 只能看到模型。

- **旋转方向**　立体视图中，按住左键左右拖动可水平转满 360°。近侧地面随手向左或向右移动。向下拖会提高俯视角，向上拖会降低俯视角，范围为 7° 到 90°。触屏可单指拖动。
- **自由平移**　按住 Shift 再用左键拖，或按住右键拖，整张图随手移动，朝向保持不变。按 M 切换平铺与立体，平铺时直接拖动即可平移。
- **缩放**　滚轮向上放大、向下缩小，也可点「＋」「－」。旋转时比例尺保持不变，自动环绕、俯仰、隐藏地名和平铺切换都保留手动缩放。高程滑杆只改变起伏的显示倍率。
- **地名与视角**　有标注时，点击地名将目标移到中心，保持当前缩放，再点同一地名退出。可隐藏和恢复地名。点「环绕」自动旋转，再点暂停。按 R 或点「复位」回到初始视角。

能操作浏览器时，离线打开新网页。选近侧地标的小圆点，短距离向右拖再向左拖，确认点随手移动。远侧点可能反向，侧边文字也可能换边。观察左下角比例尺，确认旋转一周长度不变。再检查平移、缩放和复位，逐一核对主要地名与定位点。若方向反了，排查旧版模板或旧 HTML，用本版技能重新生成并复测。不能操作浏览器时，注明交互未实测。

## Verify and hand off

- Inspect report.json and the source ranges. Compare against independent known heights when available. Report interpolation and extrapolation. Never claim a survey accuracy from a control residual.
- Check the original overlay, orientation, water levels, islands and land below sea level. Reset before capturing the opening view. Append ?lite=1 to the page URL to test software rendering.
- Deliver the standalone HTML, textured terrain.glb (metres), height.npy and report.json. State layer sources, changed inputs, model display exaggeration and limitations. Package only authorized files. Presentation is offline, including images and controls. Source links require internet.

