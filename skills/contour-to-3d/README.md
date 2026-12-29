# Windows x64 便携版

单张彩色手绘平面图做课堂沙盘时，Agent 直接按 SKILL.md 运行 map-check.exe -Sheet。以下为地形工坊说明。

请先用外层 install.ps1 安装完整版。首次安装的四份原件可提前备好，见 [运行库来源](runtime-reference.md)。安装后可双击 **地形工坊.exe** 或运行 .\terrain.exe --help。下方 Python 安装命令仅供源码开发参考。

# Contour to 3D · 等高线转交互地形

从带高程的等高线、已配准地形图或单波段高程网格生成离线三维模型。网页支持原图贴地、分层设色、等高线、地名旁注、环绕、缩放、平面与立体切换。网页可单独复制到 U 盘。每次构建还会输出以米为单位的 GLB、显示高程网格和 JSON 检查报告。

## 第六轮冰雪模型

[使用与复验](references/season.md) · [逐图分数及原始资料](references/season-results.json)

同地历史标注版的冰雪平均交并比为 90.06%，综合为 92.13%。新地区请优先参考跨区版，分别为 89.02% 和 91.68%。前者训练时用过相同地点的 2020 年历史标注，复验参照是 2021 年分类数据。两项均为固定图幅复测，只有地图且没有遥感观测时不能套用。

## 五分钟上手

使用 Python 3.10 或更新版本。建议在独立的虚拟环境安装依赖。从此文件所在目录运行以下命令。

    python -m pip install -r requirements.txt
    python scripts/terrain.py build examples/cone/raster.json -o output/cone
    python scripts/terrain.py build examples/cone/vector.json -o output/vector
    python scripts/terrain.py build examples/water/project.json -o output/water
    python -m unittest discover -s tests -v

双击任意输出目录下的 index.html。在网页中拖动旋转、按 Shift 拖动平移、滚轮缩放、点旁注聚焦。M 切换原图俯视与立体，R 复位。用近期版本的 Edge、Chrome 或 Firefox。WebGL 初始化失败时使用软件渲染，也可以在地址末尾加 ?lite=1。低配电脑建议把 resolution 设为 121。模型生成需要 Python，放映成品无需安装依赖。

## 换成自己的地图

1. 准备正北向地图及东西、南北实际跨度。裁掉图例、边框。校正斜拍视角。多份数据须同一地理范围。地图若只有山影和颜色，需另配高程。
2. 清晰的等高线图可运行以下标定命令。打开生成的 map.pick.html，右键吸取等高线颜色，填写已知海拔并左键点击对应曲线。查看青色追踪范围。每条断开的线段分别标定。峰顶和鞍部可以用已知点补充。

       python scripts/terrain.py pick mymap/map.png

3. 切换至「地名旁注」，按原图读取地名，点击地物中心。可分行保留中文名与原文。地名按重要性排序。可单独导出 labels.json，项目里使用 "labels": "labels.json"。工具不自动识别文字。由使用者或能够看图的模型核对。
4. 将下载的 project.json 与原图放到一起。已知真实高程时建议用 DEM 配原图，地名文件可复用。多张水体掩膜中白色表示水域。海洋、湖泊应分别给出水位，岛屿保持黑色。可从确认的种子像素提取候选水域，再检查岸线。

       python scripts/terrain.py water mymap/map.png --seed 10 15 --tolerance 4 -o mymap/sea.png
       python scripts/terrain.py build mymap/project.json -o result

   在项目 JSON 里添加 "water": [{"kind":"sea","level_m":0,"mask":"sea.png"}]。仅在地图基准支持时使用零米。不要把负海拔、缺测或蓝色文字直接当作海面。海色不表示深度。
5. 检查 report.json，叠加原图，核对朝向、地名、山顶、湖心岛与岸线。等高线之间是三角网插值，控制点范围以外沿用最近高度。不能从一条等高线猜出山顶，也不能从一张复杂扫描图自动得到测绘精度。

## 交给其他模型

- 支持文件型 Skill 的客户端可将整个 contour-to-3d 文件夹放到客户端的 skills 目录。入口为 [SKILL.md](SKILL.md)。
- 其他能够读文件和执行命令的模型可以将本目录作为工作目录，先读 SKILL.md 和 [字段说明](references/format.md)。命令行通过标准输出返回 JSON，报错时返回非零状态。模型无需访问原作者的工程或账号。
- 推荐指令为「读取 SKILL.md。用 examples/water/project.json 生成 output/water，检查水位和三处旁注，再交付离线 HTML、GLB 和报告。保留输入文件，不上传。」
- 演示用图均为可重建的合成测试数据。仓库不含实际旅行项目和第三方地图。保留地图和高程的出处、署名与许可，分享前确认相应权利。

## English quick start

Python 3.10+ is required to build. Install requirements.txt and run the commands above. A modern browser can display the resulting standalone HTML without a local server or Python. The same mesh is also exported as a metre-scale textured glTF binary. Callouts and animation controls are specific to the web viewer.

Use one elevation source per project. Supply an aligned DEM, calibrated contour image, or attributed GeoJSON lines. Original imagery is optional for DEM or vector projects. Separate known water levels with verified masks. Keep island holes dry. Side labels follow the projected terrain and accept a second line for original spellings. No OCR, georeferencing, external model calls or automatic bathymetry are bundled.

The repository includes two synthetic fixtures and offline tests. See [the portable instructions](SKILL.md) and [project reference](references/format.md) for integration with any agent capable of running Python. The generated grid is intended for visualization. Validate against independent observations for quantitative use.

## 冰雪覆盖、河道与高清网格

新版本为已有技能增加地表显示与本地候选分类。已配准的 DEM 可设置 "native_grid": true 保留原始采样。实际高程网格最多 120 万个采样点，最长边不超过 2,400。原有轻量输出仍然可用。

- 已有 ESA WorldCover 2021 原始类别图时，在项目里加入 "surface": {"cover":"cover.png","date":"2021","ice":true}。河道使用 "surface": {"cover":"cover.png","date":"2021","river_seeds":[[369,282]]}。务必将坐标替换为自己原图中确认的河道位置。
- 河流可加 river_ends 两个端点。屏幕引导线沿已分类的主河道绘制，线宽与实际水面宽度无关。没有分类图时可提供 ice_mask 或 river_mask。原图与真实高程也可使用 detect 模式，备选预测需要人工核查。
- 专题效果和普通分层设色可随时切换。若生成专题图层，输出目录会多出 surface.glb 和范围掩膜。演示引导线仅在网页中显示。
- [完整参数](references/surface.md) · [训练方法、模型适用范围和独立验证](references/training.md) · [训练与验证数据出处](references/asia-data.json)。

The bundled forest estimates candidate masks from an OpenTopoMap-style map plus a DEM. Prefer verified, dated land-cover inputs. The training script needs scikit-learn separately. Rendering and inference do not. The thematic viewer and GLB preserve all terrain heights outside explicit level-water masks.


## 让调用 Skill 的模型先读图

将整个 contour-to-3d 文件夹交给能读取 SKILL.md、查看原图并运行 Python 的模型。建议这样提要求。

> 请用 contour-to-3d 查看原始地图，识别河道或冰雪。记录正反例，标明不确定的地方，用本地图层核对后再生成可旋转的 3D 地形。保留原图的地名和来源。

- [读图步骤和标注格式](references/host-review.md)。先用 python scripts/review.py map.png -o review.json 生成含图片校验值的标注模板。模型填写证据和原图像素坐标。在 project.json 使用 "surface":{"review":"review.json"}。无法确认时省略专题图层。
- 地形几何仍需数字高程或已标高的等高线。模型标注负责选择类别、检查易混淆的色块和报告分歧。默认保留分类器边界。已有冰川或水体范围时优先用经过核验的资料。
- [训练方法与局限](references/training.md) · [这一版的数据、来源、分组和逐图结果](references/asia-data.json)。运行只需原来的依赖，训练需另装 scikit-learn。


## 第四轮 · 多地貌识别

支持地图与高程分割、年度光学增强及雷达融合。旧项目的默认树模型保留。新分割引擎额外安装 onnxruntime。请阅读 [使用与复验](references/context.md) 及 [49 个地区的来源和指标](references/terrain-data.json)。新增的十张有目标地图上雷达融合平均交并比为 88.0%，五张达到 90%。地图与高程模式为 71.8%。海岸与湖泊成绩只表示水面覆盖，不表示能自动确定水体类型或高程。


## 第五轮 · 低海拔冰川、盐滩与沿海地形

新项目建议使用 engine=auto。需要 ONNX Runtime，保留旧版路径。见 [运行与复验](references/ice.md) 及 [85 个图幅的数据来源](references/ice-data.json)。28 张有目标图的同批复测平均交并比为 90.59%，其中冰雪 86.48%。冻结后的最后 6 张图在修正缺测前为 88.59%。请勿将其表述为所有地图都超过 90%。

