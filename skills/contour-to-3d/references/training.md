# 地表分类器 · 第三轮亚洲地图

使用步骤见 [模型读图](host-review.md) 和 [地表叠加](surface.md)。读图模型选择类别、给出证据并标记正反例。本地分类器估计范围，先检查疑点再交付。地图图例和独立核验的覆盖图层优先。模型建议不自动转为训练标签，调用模型的参数不会改变。

## 模型与样本

- 随包附带的 assets/topomap.npz 对河道和冰雪共用一次推理。44 棵极端随机树，最大深度 15，最小叶节点样本 5，随机种子 71。65 项特征包括多尺度坡度、相对高程、谷底起伏、地图冷暖色及邻域。输入为同范围的地形图和数字高程，不含经纬度及卫星分类。
- 在 12 个地区采样 569,473 个像素，含背景 408,000、冰雪 128,686、连通水面 32,787。相邻像素相关，不能视为独立地图。区域覆盖阿尔卑斯山、科罗拉多河、喜马拉雅山、念青唐古拉山、日喀则河谷、金沙江和长江巫峡一带。
- 按地区分三折。折内算出的冰雪和河道阈值分别为 0.36 和 0.22。用 7 张历史开发图检查后调整至 0.26 和 0.64，随后固定权重及阈值。新复验区域未参与选参。每类均需在新目标图上平均交并比提高，历史开发图均值下降不超过 2 个百分点，单张有目标地图下降不超过 8 个百分点。
- 参照为 ESA WorldCover 2021 v200，冰雪使用类别 70，常年水体使用类别 80。先在每轴采样间距为原图三分之一的分类栅格中筛选超过 2,000 个像元的八邻域连通水面，再按像素中心与地图同尺度对比。该规则可能计入湖塘或漏掉极窄溪流。手动选点、地名和展示描边均不参与评分。

## 复验

| 地图 | 上一版 IoU | 本版 IoU |
| --- | ---: | ---: |
| 昆布冰川 | 39.8% | 71.9% |
| 萨普雪山 | 34.8% | 66.2% |
| 巴尔托洛冰川 | 75.6% | 83.4% |
| 泽当河段 | 0.0% | 65.1% |
| 瞿塘峡 | 77.7% | 88.3% |
| 金沙江石鼓河段 | 32.8% | 48.2% |

- 每图交集面积除以并集面积，再等权平均。三张冰雪图 50.1% → 73.8%，三张河道图 36.8% → 67.2%。马来拉山原预计有主河道，实际仅见细溪，参照中无满足门槛的水面，故保留为空目标对照并补充泽当河段。两版在该图均未检出主河道。另一张高原湖畔对照图没有冰雪参照，旧版误报 102,297 个像素，本版 0。两张对照图均不计入平均值。
- 历史开发图中，冰雪平均 65.3% → 65.8%，河道平均 57.5% → 59.2%。摩押河谷下降 3.8 个百分点，罗讷冰川下降 1.9 个百分点，伯尔尼纳下降 0.3 个百分点。详见 [逐图指标与数据来源](asia-data.json)。
- 同为 OpenTopoMap z12。区域切片互不重叠，一些图属同山系、河流或同一幅大范围卫星产品。地图符号、制作时间和卫星资料有差异。样本量有限，不外推到纸图、其他地图配色、实时积雪、洪水或测绘工作。更新阈值后须另选复验区域。

## 复现与增训

把配套训练包的 data 目录放在 Skill 根目录，安装 requirements.txt 和 scikit-learn。训练环境使用 scikit-learn 1.9.1。建议保留候选模型，复验后决定是否替换。

    python scripts/train.py data/manifest.json --out trial.npz --report trial.json
    python scripts/calibrate.py data/manifest.json --out fold-thresholds.json

manifest.json 中 train 用于训练，test 为历史开发图，holdout 包含新增目标图及马来拉山，control 为湖畔对照。训练程序不读取 holdout、control。每个区域需提供朝北 RGB 地图 map、同范围的米制高程 dem、整数分类图 cover、宽高 size_m。训练区域按地理分组填 fold。河流增加 channels，复验时 target 1 代表冰雪，2 代表常年水体。校准输出为折内参考值，部署阈值记录在 assets/thresholds.json。详细分类图和原始链接在训练包中。保留的 vision-data.json 和 training-data.json 是历史档案。

© OpenStreetMap contributors, SRTM · © OpenTopoMap (CC BY-SA) · Mapzen Terrain Tiles · Zanaga et al., ESA WorldCover 2021 v200 (CC BY 4.0). Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium. Cropped, aligned and resampled. [地图](https://opentopomap.org/about) · [OSM](https://www.openstreetmap.org/copyright) · [高程](https://github.com/tilezen/joerd/blob/master/docs/attribution.md) · [ESA 分类数据](https://doi.org/10.5281/zenodo.7254221)。
