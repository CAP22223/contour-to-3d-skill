---
name: contour-to-3d-lite
description: 用自带的 Windows x64 程序从实测 DEM、标定等高线图、GeoJSON 等高线生成单文件离线 3D 地形网页和带贴图的 GLB。用于等高线转三维、地名旁注、地形粗模、演示、冰雪和水体的候选范围判断。Use for contour maps, height grids, lightweight terrain models, snow and water masks, interactive HTML and GLB export without Blender or Python.
---

# Contour to 3D Lite

在此文件所在目录运行 `terrain.exe`，或者用完整路径调用它。运行端只需 Windows 10/11 x64 和现代浏览器。不要通过在线转换服务传图。无需 Python、Blender、CUDA、Node 或其它下载。若使用的 AI 不能执行本机命令，准备好项目文件并交付给用户本地打开。不要声称已运行。

## 还原地形

1. 检查地图、图例、比例尺、坐标方向和高程单位。按原图的有效区域裁掉边框、图例与边注。核对地图与高程用的是同一范围及朝向。记录底图和数据来源。没有高程依据时只生成标定页，说明还缺哪些数值。禁止按亮度、颜色或想象虚构高程。
2. 把项目和素材放在同一可写目录。项目内的文件名使用相对路径。设置实际地面宽深 `size_m`，单位米。选择以下一种高程来源。
   - 已配准 DEM 用 `dem`，支持二维 C 顺序 NPY、带逗号的纯数值 CSV、空格分隔的 TXT、16 位灰度图。用 `height_scale` 和 `height_offset_m` 换算为米。先处理 NoData。栅格行从北到南，图像左上角为像素原点。程序不做自动地理配准。
   - 等高线图用 `texture` 加 `raster`。观察等高线笔色，核对每条线的数值，用像素坐标给每条连通线至少一个种子 [x,y,米]。分别标定被文字隔开的线段。可在独立的同尺寸透明度已展平的线稿中用 `raster.file` 指定提取底图。画面与高程对不齐、种子误连时停止，清理线稿再做。
   - 矢量等高线用 `lines` 指向 GeoJSON FeatureCollection，支持 LineString 和 MultiLineString。属性默认 `elevation`，也可指定 `field` 或恒定 Z。用 `space: "pixels"` 或给定同坐标系下的 `bounds: [左,下,右,上]`。没有图片时设置 `pixels: [宽,高]`。
3. 对等高线项目，至少标定两个不同高度。用 `points: [[x,y,米]]` 标峰顶和鞍部。插值只在观测条件下估算。海面和湖面分别提供与底图相同像素大小的黑白掩膜和已知水位。不同水体不得相交。不要把整条有落差的河流设成一个高度。
4. 从原图辨认地名，优先标记需要讲解的山峰、岛屿和聚落。用 `labels: [{"name":"中文名","local":"原文","xy":[x,y]}]` 或导出地名文件名。标点放在真实位置，避免把标签文字中心当作地物中心。无法核实就留空。模型只绘制提供的标签，不做 OCR。
5. 用下方命令生成成果。指定新路径，程序拒绝覆盖非空目录。复核原图贴地和水位。交付 `index.html` 的可打开路径、`terrain.glb` 和 `report.json`，说明估算和缺失之处。HTML 自带数据，可改名、移动或复制到 U 盘。GLB 以米为单位，Y 轴向上，带展示底座。网页高程倍率不改变导出高程。

## 离线网页操作与验收 · Offline controls

默认采用白色界面、深色标题、蓝色控件和带引线的地名卡片。沿用内置模板和输入项目的地图配色，除非用户另有要求。从当前 Skill 目录调用随包的建模工具，输出到新目录。交付时用用户的语言简述旋转、平移、缩放、地名聚焦和复位，并给出可打开的 `index.html` 路径。地名和交互在 HTML 中，单独打开 GLB 只能看到模型。

- **旋转方向**　立体视图中，按住左键左右拖动可水平转满 360°。近侧地面随手向左或向右移动。向下拖会提高俯视角，向上拖会降低俯视角，范围为 7° 到 90°。触屏可单指拖动。
- **自由平移**　按住 Shift 再用左键拖，或按住右键拖，整张图随手移动，朝向保持不变。按 M 切换平铺与立体，平铺时直接拖动即可平移。
- **缩放**　滚轮向上放大、向下缩小，也可点「＋」「－」。旋转时比例尺保持不变，自动环绕、俯仰、隐藏地名和平铺切换都保留手动缩放。高程滑杆只改变起伏的显示倍率。
- **地名与视角**　有标注时，点击地名将目标移到中心，保持当前缩放，再点同一地名退出。可隐藏和恢复地名。点「环绕」自动旋转，再点暂停。按 R 或点「复位」回到初始视角。

能操作浏览器时，离线打开新网页。选近侧地标的小圆点，短距离向右拖再向左拖，确认点随手移动。远侧点可能反向，侧边文字也可能换边。观察左下角比例尺，确认旋转一周长度不变。再检查平移、缩放和复位，逐一核对主要地名与定位点。若方向反了，排查旧版模板或旧 HTML，用本版技能重新生成并复测。不能操作浏览器时，注明交互未实测。

## 调用

```powershell
.\terrain.exe demo -o "D:\Maps\demo" --open
.\terrain.exe pick "D:\Maps\map.png"
.\terrain.exe build "D:\Maps\project.json" -o "D:\Maps\result"
.\terrain.exe segment "D:\Maps\project.json" -o "D:\Maps\masks"
```

`pick` 在图片旁生成离线标定页。用 `--open` 自动打开。把网页导出的 JSON 放回图片旁，随后执行 `build`。可以直接用 `examples/cone/raster.json`、`examples/cone/vector.json`、`examples/water/project.json` 或 `examples/ice/project.json` 测试。

```json
{
  "title": "山峰地形",
  "texture": "map.png",
  "dem": "height.npy",
  "size_m": [5000, 4000],
  "resolution": 201,
  "interval_m": 50,
  "exaggeration": 1.3,
  "style": 0,
  "labels": [],
  "sources": []
}
```

`resolution` 为长边采样数，范围 32 至 401。实测高程可用 `native_grid: true` 保留最多 120 万点、单边不超过 2400 点的原始网格。贴图上限 1600 万像素。网页样式 0 为原图，1 为分层设色，2 为等高线。`lighting` 默认为 0.84，自带晕渲的地图可设为 0。`texture_label` 可指定图层名称。原图中的来源署名要保留，并把来源标题和网址写进 `sources` 数组，元素可用 `{"label":"出处","url":"https://…"}`。

## 冰雪和水体

对含有地图和已配准 DEM 的项目，`segment` 单独导出两种掩膜，或用 `surface: true` 在 `build` 时同时生成专题地图、`surface.glb` 和掩膜。输入要求 24 至 1200 像素每边，总像素不超过 410000。大图应另存一份相同范围的低分辨率识别项目，保留高清工程。不要把用于评估的真值图作为输入。

识别模型面向 OpenTopoMap 一类地形图。优先用图例、地图文字、海岸线和高程核实结果。陆地积雪与冰川合并判断，水体不区分海湖河。易错处包括窄河、多汊河道、冰碛物、盐滩和密集文字。掩膜只用作候选，不会修改高程。不能用它推断实时雪线、冰厚、河深或水下地形。多时相光学、雷达和逐年复核请使用完整版 `contour-to-3d`。
