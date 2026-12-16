# 第五轮 · 冰雪和水体的区域识别

## 使用

需要朝北的地图与配准的米制高程。神经网络需额外安装 onnxruntime，浏览器播放生成的 HTML 无需该依赖。新项目建议在 surface 中填写 engine 为 auto。用户已有旧项目可继续沿用旧配置。脚本不会自动联网。卫星资料需另外提供，来源和尺寸见 [波段文件说明](context.md)。优先使用已核对的覆盖资料。调用模型先检查原图、图例和地名，再按 [原图读图步骤](host-review.md) 准备 review.json。

    "surface": {"engine":"auto","review":"review.json","bands":"bands.npy","supplement":"supplement.npy"}

只需查看候选范围时可使用以下命令。只输入地形图和高程时，省略两个波段路径即可。详细项目参数见 [项目格式](format.md)。

    python scripts/segment.py project.json ice -o ice-check
    python scripts/segment.py project.json water -o water-check

| engine | 作用 |
|---|---|
| auto | 有完整光学、植被指数及雷达资料时采用 adaptive。缺文件、整组雷达无观测或光学信息不足时走 relief。检查预测报告的 fallback 和所选引擎。畸形数组、错位或未知投影需先校正 |
| relief | 仅地图和高程。本轮网络与旧版地图网络等权平均。没有支持数据时不要将本模式的成绩说成影像增强成绩 |
| icefusion | 第五轮联合模型。按照开发图选定的权重分别整合宽范围网络、小感受野网络及原融合网络 |
| adaptive | 第五轮联合模型的冰雪分支与第四轮融合模型的水面分支。分支是在对比复验结果后决定的 |
| context / spectral / fusion | 第四轮的地图、光学及融合模式。历史记录与输入见 context.md |

新训练网络分别使用原方向和转置图幅推理，再将得分图还原并平均。阈值和混合权重见 assets/context.json。冰雪和水面独立判别，得分不能作为概率保证。单独判断水面不区分海、湖、河，也不推断湖面高程。检查原图、图例和边缘后，再将确认的海面和湖面按各自高程加入项目。河道沿地形保持高差。

可视化之前检查湖岸、阴影、裸岩、浅滩、盐壳和碎石覆盖区。低起伏区域大面积冰雪预测会触发核验保护。若地形第 97 和第 3 百分位高程之差小于 180 米，且模型识别出冰雪，自动三维叠加会要求核验资料。该条件也能拦下真实平原雪面。原始预测仍可用 segment.py 检查。结果不用于测量雪深、冰体厚度和实时雪线。

## 数据与测试

85 个不重叠图幅，含 43 个训练区、6 个参数选择区、2 个开发对照区、28 个计分区、6 个无冰雪对照区。训练输入为 OpenTopoMap z12、Mapzen 数字高程与可选 Sentinel-1/2 的年度合成数据。标签使用 ESA WorldCover 2021 v200，70 为冰雪，80 为常年水面。对照与增强模型共享一部分观测数据。分数是与该产品的一致性。所有地图来自同一种制图样式，不能外推至所有教材和扫描件。

按图幅计算区域交并比，所有有目标图等权平均。水面参照只保留稠密分类中超过 2,000 个样本的八邻域连通区域。每张图回采至原图像素，空目标单独记录误报。胡德河谷的水面参照集中于图幅北缘。连续全雪图对边界识别要求较低。

| 测试组 | 数量 | 原始分地物模型 | 自动模式同批复测 |
|---|---:|---:|---:|
| 第四轮保留图 | 10 | 88.20% | 88.20% |
| 首批新增图 | 12 | 92.60% | 92.60% |
| 规则冻结后独立采集 | 6 | 88.59% | 90.58% |
| 总计 | 28 | 90.17% | 90.59% |

第一次按原定规则训练的联合模型 icefusion 在首批新增图上为 92.10%，在全部 28 张计分图上为 89.81%。第四轮 fusion 在同一批 28 张图为 90.46%。自动模式的结果包含看过盲测表现之后所作的缺测处理。格陵兰罗素冰川没有对应雷达瓦片，训练包用零保存缺测标记。冻结模型的 6 张成绩为 88.59%，其中有完整雷达资料的 5 张为 91.80%。修正后相同 6 张为 90.58%，该修正尚未经另一批全新图幅验证。单张冰雪图和所有地形都达到 90% 的目标仍未实现。

自动模式冰雪 12 张平均 86.48%，河道 9 张平均 91.08%，湖海 7 张平均 97.02%。其中阿拉斯加马塔努斯卡冰川只达到 56.72%。在没有冰雪的阿塔卡马盐滩，模型在保护启动前误报 34.88% 的像素。只用地图和高程的 relief 组合在 28 张图上为 81.31%。详见 [逐图分数、原始链接与坐标](ice-data.json)。

## 复现与继续训练

将训练包解压至 Skill 根目录得到 data 文件夹。对照使用同一批图，不改动训练权重。命令需要空闲的输出文件名。前两行分别复现冻结模型的末轮盲测与校正后的交付结果。报告不将零目标当作满分。

    python scripts/benchmark.py data/scenes.json adaptive --group blind --out blind.json
    python scripts/benchmark.py data/scenes.json auto --group all --out all.json
    python scripts/benchmark.py data/scenes.json relief --group all --out maps.json

增训使用 PyTorch 和 ONNX，训练环境为 RTX 5080、PyTorch 2.14.1、ONNX 1.18.0。训练时只有 train 场景进入优化器。随机裁块、反射、转置、绝对海拔扰动、图层遮蔽和按图幅计算的重叠损失共同使用。随机训练有数值差异。以下指令另存候选模型，使用新的地理区域复验后再替换已部署文件。

    python scripts/train_ice.py data/scenes.json wide --seed 907 --steps 3100 --out wide-trial.onnx
    python scripts/train_ice.py data/scenes.json local --seed 193 --steps 2700 --out local-trial.onnx
    python scripts/train_ice.py data/scenes.json map --seed 447 --steps 2750 --out map-trial.onnx

来源为 [OpenTopoMap](https://opentopomap.org/about)、[OpenStreetMap](https://www.openstreetmap.org/copyright)、[Mapzen](https://github.com/tilezen/joerd/blob/master/docs/attribution.md)、[ESA 年度合成数据](https://esa-worldcover.org/en/data-access) 和 [WorldCover 2021](https://doi.org/10.5281/zenodo.7254221)。地图数据 © OpenStreetMap contributors, SRTM。Cartography © OpenTopoMap (CC BY-SA). Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium.
