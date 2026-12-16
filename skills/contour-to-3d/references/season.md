# 第六轮冰雪模型

## 选用哪一版

| 使用方式 | 12 幅冰雪平均 IoU | 28 幅综合平均 IoU | 训练条件 |
|---|---:|---:|---|
| 第五轮自动 | 86.48% | 90.59% | 原有地图、高程及可用卫星合成数据 |
| seasonal 跨区模型 | 89.02% | 91.68% | 新增监督来自原图幅以外的地带，与 85 幅原图均相隔至少 1.2 公里 |
| regional 历史标注版 | 90.06% | 92.13% | 另用过同地区 2020 年标注训练，按 2021 年参照复验 |

区域版 12 幅冰雪中有 8 幅达到 90%。马塔努斯卡冰川仍只有 65.07%，需人工核对冰舌、阴影和碎石。约斯特谷冰原的参照几乎占满整图。参照为年度分类，不能推断当前雪线、雪深或永久冰体的实际边界。没有历史标注的地区优先参考跨区结果。两种模型均用过邻近地区训练样本，尚无新山系盲测。区域版是固定地点的跨年标注迁移实验，训练见过这些地点的遥感特征和较早年份的标签。2021 年产品的部分规则也使用 2020 年辅助资料，详见 [ESA 手册第 9 页](https://esa-worldcover.s3.eu-central-1.amazonaws.com/v200/2021/docs/WorldCover_PUM_V2.0.pdf#page=9)。两个年份有关联。

两版的推理都不读取分类图、训练标签、地点名或坐标。2021 年图内答案仅用于评分。采用原始 28 幅有目标地图，每图先计算交集面积除以并集面积，再对图取算术平均。另列 6 张没有冰雪的对照，不算入均值。只有冰雪目标的 12 个地点配有新增观测。9 幅河道、7 幅湖海与 6 张无雪对照继续用第五轮自动分支，输出逐图核过。阿塔卡马盐滩原始冰雪误报 34.88%，不可自动采信。控制组衡量的是回退分支，未验证新分支的盐滩误报率。此前的盲测图现已使用多次，本轮是复验。逐图真阳性、误报、漏报及来源见 [season-results.json](season-results.json)。

## 调用

在 Skill 目录安装 requirements.txt 和 onnxruntime。已有配准数据时，推理和离线浏览不联网。新区域使用 auto。有完整的增强观测时选择 seasonal。旧工程没有 observations 时按原来的 adaptive 或 relief 路径运行。历史标注实验需明确指定 regional。使用过历史标注的地点见文末清单。不要将区域模型数字套用到地图单图识别。

    "surface": {"engine":"regional","detect":true,"ice":true,"bands":"bands.npy","supplement":"supplement.npy","observations":"observations.npz"}

    python scripts/segment.py project.json ice -o ice-check
    python scripts/terrain.py build project.json -o terrain-out

先看原图、图例、冰川形态与证据，检查匹配程度。遵循 [人工核对说明](host-review.md)。模型只给候选。现有可靠矢量、实地记录或用户确认的遮罩可走独立的人工核对流程，不能冒充模型预测。

## 新地图的观测配准

仅支持正北朝上、z12、Web Mercator 整像素对齐的 64–640 像素方图，每像素 10–39 米。提供 extent.json，包含 z、x0、y0、off、n 及 mpp，含义依次是缩放层级、西北角瓦片列、行、从该瓦片左上角起算的像素偏移 [dx,dy]、裁切边长和中心位置米每像素。示例为阿拉斯加马塔努斯卡。任意屏幕截图需要先配准，不能套用示例位置。

    {"z":12,"x0":366,"y0":1148,"off":[0,0],"n":512,"mpp":18.10044528623999}

只在需要新区域观测时执行网络获取。另装 requests、pyproj、zstandard 和 duckdb。下载 [年度卫星特征索引](https://data.source.coop/tge-labs/aef/v1/annual/aef_index.parquet)。下载会把区域坐标用于查询公开影像目录，不上传原图。首轮需要下载多个栅格分块，建议保留缓存。此命令默认获取两个年份的原始观测。数据缺失或源站临时不可用时可沿用不含 observations 的第五轮配置。

    python scripts/prepare_ice.py extent.json --cache public-cache --index aef_index.parquet -o aligned --two-years

使用 aligned 中的 bands.npy、supplement.npy、observations.npz。请将来源记录与项目一起保存。NPZ 仅含 2021 年 64 通道年度卫星特征 alpha、四期两波段 dates、原生 RGBNIR 四通道 native、雷达三通道 sar 和 2020 年 12 通道 previous。数据均以图像像素中心为配准基准，特征为 int8，其余为 uint16。高纬缺失雷达数据以 0 表示。第一阶段按点位映射到传感器源格网，输出仍与原地形图像素对齐。模型不能提升原图的测绘精度。季节窗口按南北半球和纬度粗分，四期为基于整景云量、阴影、时段及图幅覆盖选择的观测。局部可能残留云层。

## 离线复验

将单独的 evaluation 包解压到 Skill 根目录，包含 data、expected。无需训练数据。每次选择全新的输出文件名。

    python scripts/benchmark.py data/scenes.json auto --group all --out geo.json
    python scripts/benchmark.py data/scenes.json regional --group all --out regional.json

复验脚本仅在增强观测文件存在时选增强分支。2021 地表覆盖参照 cover.png 在推理结束后用于计分。每图统计记录可与 expected 下的文件核对。推理默认使用 CPU。既有低配设备可直接使用 demo 内的静态 HTML，无需运行 Python。

## 从头训练

独立的 training 包含 ring/ 及训练记录。图幅内的 2021 年标签已留空。训练需 PyTorch 和 ONNX，推荐 CUDA。y.npy 是 2021 年外围监督，historic.npy 是同位置的 2020 年历史监督。区域版用历史标签填补外围以外的训练目标，输入始终是原始观测与 DEM。N2 和 Y1 均不使用历史标签。H1 作为 H2 的初始权重。训练预设、混合方式和阈值如下。阈值在昆布、萨普、巴尔托洛三张开发图上选择。曾比较多轮网络，所以仍需要外部独立验证。随机训练结果可能略有差异。

    python scripts/train_season.py ring/training.json --out N2.onnx --native --sar --steps 3150 --drop .06 --seed 832
    python scripts/train_season.py ring/training.json --out Y1.onnx --native --sar --twoyears --steps 3550 --drop .09 --seed 903 --patch 64 --batch 16
    python scripts/train_season.py ring/training.json --out H1.onnx --native --history --sar --steps 5500 --drop .055 --seed 58
    python scripts/train_season.py ring/training.json --out H2.onnx --native --resume H1.pt --history --sar --steps 4150 --drop .005 --seed 611 --fixed --patch 60 --batch 14
    python scripts/train_season.py ring/training.json --out YH1.onnx --native --history --sar --twoyears --steps 6000 --drop .03 --seed 771 --fixed --patch 60 --batch 14

| 交付模型 | 组成 | 阈值 |
|---|---|---:|
| seasonal | N2 与 Y1 各一半，分别对应 ice-geo-a 和 ice-geo-b | 0.40 |
| regional | H2 与 YH1 各一半，分别对应 ice-reg-a 和 ice-reg-b | 0.35 |

两个模型均剔除少于 20 个像素的 8 连通分量。历史范围为昆布、萨普、巴尔托洛、贝克、马塔努斯卡、格雷、门登霍尔、布雷扎梅库尔、甘加普尔纳、费德琴科、圣拉斐尔、约斯特谷、阿萨巴斯卡、干城章嘉峰及罗素。坐标、瓦片及年度数据直链见训练数据各目录与 sources.json。

## 资料

[ESA WorldCover 2020](https://doi.org/10.5281/zenodo.5571936) 与 [2021](https://doi.org/10.5281/zenodo.7254221) · [ESA 年度合成数据](https://esa-worldcover.org/en/data-access) · [Earth Search](https://earth-search.aws.element84.com/v1/) · [Google Satellite Embedding V1](https://registry.opendata.aws/aef-source/) · [高程](https://github.com/tilezen/joerd/blob/master/docs/attribution.md) · [底图](https://opentopomap.org/about)

Contains modified Copernicus Sentinel data (2020–2021) processed by ESA WorldCover consortium. Google Satellite Embedding V1 © Google, LLC, CC BY 4.0. Map data © OpenStreetMap contributors, SRTM. Cartography © OpenTopoMap, CC BY-SA. 仅在来源许可范围内使用。
