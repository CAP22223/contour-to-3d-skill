# 多地貌识别和 90% 目标复验

## 先选择输入

调用 Skill 的模型先看原图，确认地图比例、地名、河道、积雪和水域类型。高原、盐沼、浅色岩石、阴影与等高线密集区优先核对。地形图、数字高程、可选波段必须同向、同像素中心、同覆盖范围。没有高程或等高线高程标定时，不凭颜色捏造高度。

| engine | 必需输入 | 推荐场景 |
| --- | --- | --- |
| forest | 原图和高程 | 兼容旧项目。省略 engine 时保留原推理路径 |
| context | 原图和高程 | 新图的离线分割。对冰雪同时检查 forest 的结果 |
| spectral | 另加 bands.npy | 具有配准光学资料的图幅 |
| fusion | 另加 bands.npy 与 supplement.npy | 具备光学、雷达和植被指数的图幅 |

后三种需要安装 onnxruntime，推理使用 CPU。训练和查看 HTML 不在同一台机器也可以。HTML 离线使用，浏览器端不需要 Python 和 ONNX。缺少波段时不要拿彩色地形图填充。使用 context 或 forest 并说明条件。

## 在项目中使用

先读 host-review.md，尽量标注真实的正反例。以下内容为 project.json 的 surface 字段示例。其余项目参数按 format.md 填写。

    "surface": {"engine":"context","review":"review.json"}

    "surface": {"engine":"fusion","bands":"bands.npy","supplement":"supplement.npy","review":"review.json"}

没有读图标注时可以用 detect=true 与 ice=true 或经过确认的 river_seeds。带有 cover 或经核验的掩膜时优先使用该资料。报告中保留 engine 与阈值。供课堂展示的地物应先检查轮廓。

只需候选范围时可运行以下命令。先准备 texture、dem、size_m、surface.engine 及所需波段。输入为正北向原图与同分辨率的米制 NPY 高程，面积上限 180 万像素。下列命令分别将掩膜、得分图和摘要写入新目录。

    python scripts/segment.py project.json ice -o check-ice
    python scripts/segment.py project.json water -o check-water

得分图不能直接当成测量置信区间。水域候选可能同时包含海、湖与河流。核实水系、连通性及水位后分别建模。海面与湖面分别使用 water 数组中经确认的 kind、mask 和 level_m，河流沿地形保持高差。不可拿整幅水面掩膜自动压平所有水系。

模型可能把盐湖、干涸湖盆、白纸或起伏较低的高地误识别为雪。审核时看 prediction.json 的 review_required。区域第 97 与第 3 高程百分位之差小于 180 米且出现冰雪预测时，神经网络路径停止自动叠加，需核验冰雪掩膜或分类资料。该经验保护也可能拦下真实平坦雪原。复验按保护前的原始结果计算。原图证据不足时保留原图，标为待核查。只有明确指向一处地物的点不能代表整片边界。

## 可选的公开影像

配套训练包中的每个区域已含所需波段。新增地图如果有可靠的 XYZ 坐标，可在用户允许联网取数时使用 public_bands.py。它只向 ESA 数据桶请求公开影像范围，不上传图片或原始文件。需要 requests 和 tifffile。查询会暴露请求的地理范围。

    python scripts/public_bands.py desc.json --fusion --cache local-cache -o aligned

适用于缩放级别 12 的正北向 XYZ 方形裁图。desc.json 中 z 为 12，x0 和 y0 是左上 256 像素瓦片的整数编号。off 是首像素相对该瓦片左上角的横纵像素偏移。n 为边长，范围 32 至 1024。使用原像素中心，不能对经过缩放的截图直接套用。示例见数据包 data/santorini/desc.json。省略 --fusion 仅取光学波段。记录输出的 txt 直链和影像日期。

- bands.npy 形状为 H × W × 6，类型 uint16。依次为红、绿、蓝、近红外和两个短波红外波段，按 10,000 倍反射率存储。使用 Sentinel-2 年合成 RGBNIR 的一级概览和 SWIR 原始格网，在地图像素中心采样。
- supplement.npy 为同形 uint16。前三通道为 Sentinel-2 年合成 NDVI 产品的三个原始编码波段，缺测值以 125 代入。后三通道为 Sentinel-1 VVVHratio 年合成产品的一级概览原始数值。仅测试 2021 v200 对应产品。
- 两类输入均不含 WorldCover 分类值。使用这些卫星资料的模型与参照共享部分观测来源，所以结果表示与参照产品的重合度，不代表独立地面真值。

## 训练、复验及边界

图幅共 49 个，21 个训练区、15 个历史开发和对照区、13 个新增复验区。训练与复验切片不重叠。原图均为 OpenTopoMap z12。训练标签采用 ESA WorldCover 2021 类别 70 和 80，其余为背景，缺测不计。训练采用随机裁块、翻转与转置。复验中对常年水体先在每轴采样密度为地图三倍的参照中保留大于 2,000 个像元的八邻域连通片。按像素中心回采后，用交集除以并集。预测去除小于 20 像素的冰雪碎片和小于 60 像素的水体碎片。历史有目标图用于校准阈值。上一版树模型沿用原后处理。

| 10 张新增有目标图 | 上一版 | 地图与高程 | 光学增强 | 雷达融合 |
| --- | ---: | ---: | ---: | ---: |
| 冰雪 3 张 | 61.5% | 60.1% | 67.7% | 74.1% |
| 河道 4 张 | 54.3% | 61.3% | 88.2% | 91.5% |
| 湖泊及海岸 3 张 | 92.9% | 97.6% | 97.6% | 97.2% |
| 逐图等权平均 | 68.0% | 71.8% | 84.9% | 88.0% |

雷达融合 5 张达到 90%。胡德河谷北缘的参照水面仅占图中最北侧的部分像素，内部细溪没有进入参照。剔除该图后其余三张河道平均 89.7%。另有三张无冰雪图检查误报，雷达融合在索诺拉沙漠、阿塔卡马盐滩和乌尤尼盐沼分别误报 0%、29.5%、37.3%。上述成绩不应推广到所有地形或地图风格。输入为已知目标类别，未计地名识别、类别选择或高程测量的准确度。

解压训练包到 Skill 根目录。常规推理不需要 PyTorch。训练环境为 PyTorch 2.14.1、ONNX 1.18 和 CUDA，本机复验使用 ONNX Runtime 1.31.1。随机训练可能产生轻微差异。复验会重新读取打包模型并仅计算新增图，空目标单列。使用以下命令另存试验权重和复验结果。

    python scripts/train_context.py data/scenes.json map --seed 227 --steps 2500 --out candidate-map.onnx
    python scripts/train_context.py data/scenes.json spectral --seed 81 --steps 1650 --out candidate-spectral.onnx
    python scripts/train_context.py data/scenes.json fusion --seed 617 --steps 2250 --out candidate-fusion.onnx
    python scripts/benchmark.py data/scenes.json fusion --out benchmark.json

[逐图指标、坐标、原始链接](terrain-data.json) · [ESA 年度合成影像](https://esa-worldcover.org/en/data-access) · [分类参照](https://doi.org/10.5281/zenodo.7254221) · [地图](https://opentopomap.org/about) · [高程出处](https://github.com/tilezen/joerd/blob/master/docs/attribution.md)。Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium.
