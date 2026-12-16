# 数据来源与署名

## 圣托里尼高程与影像

[交互地形](index.html) 和首页的动态预览来自同一份离线三维模型。打开网页，点击「数据来源」可查看该模型完整的输入出处。

- [Sentinel-2 L2A 数据说明](https://registry.opendata.aws/sentinel-2-l2a-cogs/) · [2024 年 8 月 19 日原始影像](https://sentinel-cogs.s3.us-west-2.amazonaws.com/sentinel-s2-l2a-cogs/35/S/LA/2024/8/S2B_35SLA_20240819_0_L2A/TCI.tif)。Contains modified Copernicus Sentinel data (2024) processed by ESA. Sentinel-2 L2A COG via AWS Open Data / Element 84.
- [Copernicus DEM GLO-30](https://registry.opendata.aws/copernicus-dem/). Map surface modified from Copernicus DEM. Produced using Copernicus WorldDEM-30 © DLR e.V. 2010–2014 and © Airbus Defence and Space GmbH 2014–2018 provided under the European Union and ESA. All rights reserved.
- 地名核对与制图参考使用 [© OpenStreetMap 贡献者](https://www.openstreetmap.org/copyright) 和 [© OpenTopoMap](https://opentopomap.org/about)，制图参考适用 [CC BY-SA](https://creativecommons.org/licenses/by-sa/3.0/)。

影像经过裁剪、配准、调色和地形晕渲。蓝绿水色凸显岸线，不代表实际水深。高程显示倍率为 4.35，底座仅供展示。

## 示例、数据和模型

- [双水面小岛](water.html) 是合成地形，输入见 [water](../skills/contour-to-3d/examples/water)，生成逻辑见 [create_water.py](../skills/contour-to-3d/examples/create_water.py)。外海与内湖取值仅供功能测试。
- [等高线锥体](../skills/contour-to-3d/examples/cone) 为带已知高度记录的合成样例。
- 轻量版冰雪示例、Mapzen Terrain Tiles、ESA WorldCover 及原生组件的出处和许可见 [NOTICE](../skills/contour-to-3d-lite/licenses/NOTICE.txt)。
- [训练与复验方法](../skills/contour-to-3d/references/training.md) · [分地区数据来源](../skills/contour-to-3d/references/ice-data.json) · [历史标注与跨区评估](../skills/contour-to-3d/references/season.md)。

## 代码与第三方材料

本仓库保留各项资料的独立署名和使用条件。项目原创代码与技能指令采用 [Apache 2.0](../LICENSE)。名称、图标、权重、地图及宣传素材遵循[各自的使用条件](../RIGHTS.md)。轻量版使用的第三方组件许可随 [licenses](../skills/contour-to-3d-lite/licenses) 一并提供。Windows 完整版运行库另行打包，随包保留依赖的许可文件。

仓库中的动画为实际网页画面的无声录制，未使用宣传短片的配乐。
