<p align="center"><img src="docs/media/icon.png" alt="Contour to 3D" width="104"></p>
<h1 align="center">Contour to 3D</h1>
<p align="center"><strong>让 AI Agent 把标定等高线或高程网格变成带地名的离线三维地形网页。</strong></p>
<p align="center">An Agent Skill for interactive terrain from calibrated contours or elevation grids.</p>
<p align="center"><a href="#用自己的地图">输入地图</a> · <a href="#选择版本">选择版本</a> · <a href="docs/TESTS.md">测试记录</a> · <a href="README.en.md">English</a></p>

![圣托里尼三维地形及五处跟随地形转动的地名标注](docs/media/showcase.webp)

*圣托里尼群岛 · 实际网页录制，显示高程放大 4.35 倍。岛屿位置与高程取自 [地图和高程资料](docs/SOURCES.md)。*

## 先试一下

下载仓库后，双击 [docs/index.html](docs/index.html)，用浏览器离线打开。GitHub 文件页显示 HTML 源码，可点下载按钮保存后再打开。

先点「伊亚」，再按 **R** 返回圣托里尼全景。网页默认使用白色界面和蓝色控件，地名显示在两侧。按住鼠标左键拖动，观察锡拉岛、锡拉夏岛与新卡梅尼岛的位置。滚轮调好大小后，转动、俯仰和自动环绕都保留当前缩放。按 **M** 看俯视图。

想核对水位时，试试更小的[双水面合成岛](docs/water.html)。外海为 0 米，内湖为 160 米。

## 选择版本

| 使用方式 | 从哪里开始 | 适合什么任务 |
| --- | --- | --- |
| Windows x64 轻量版 | Releases 中的 `contour-to-3d-lite-Win64.zip`，约 1.88 MiB | 课堂展示、PPT 汇报、快速建模和低配电脑 |
| Windows x64 完整版 | Releases 中的 `contour-to-3d-Win64.zip`，约 116.90 MiB | 复杂地形、更多识别模型及多源数据分析 |
| 源码 | [Python 版](skills/contour-to-3d/README.md) · [Lite 构建方法](skills/contour-to-3d-lite/src/BUILD.md) | 修改算法、复验结果或移植到其他环境 |

两个 Windows 包都可直接解压使用，无需另装 Blender、Python 或 CUDA。仓库中也保留了可直接试用的 [Lite 技能目录](skills/contour-to-3d-lite)。完整运行库单独随发行包提供。

## 交给 Agent

1. 将一个完整技能目录解压到可读写的工作区。支持 Skill 的客户端可以按各自的方式安装，或直接让能读文件、运行本地命令的 Agent 读取相应的 `SKILL.md`。
2. 把下面这段发给 Agent。首次试用建议先用内置示例，输出到工作区内的新目录。

> 请读取 contour-to-3d-lite/SKILL.md，用随包的 examples/water/project.json 生成一份可以离线打开的三维地形网页。保留湖心岛、内湖和外海，核对两个水面高度。给我网页路径，告诉我怎么拖动、缩放和点击地名，并说明哪些操作实际验证过。

3. 打开结果里的 `index.html`。做汇报时，带走这一个文件即可。需要继续编辑网格时用 `terrain.glb`。地名、交互控件和底图切换保存在网页中。

也可以在解压后的技能目录内用 PowerShell 直接运行。

```powershell
.\terrain.exe build .\examples\water\project.json -o .\output\island
```

## 用自己的地图

- **等高线图**　标定各条线的高程、范围和单位。可参考[等高线示例](skills/contour-to-3d/examples/cone/raster.json)。
- **高程网格**　使用与底图范围、方向一致的 DEM。海水和内湖应分开提供掩膜与水位。
- **地名**　按原图核实名称和原文，定位到实际山峰或岛屿。支持 Agent 协助读图和人工标注。普通图片不会自动提供精确高程和全部地名。

[项目字段与示例](skills/contour-to-3d/references/format.md) · [用 Agent 核对原图](skills/contour-to-3d/references/host-review.md)

## 操作

| 目标 | 操作 |
| --- | --- |
| 水平旋转 | 左键或单指左右拖动，可转满一圈。近侧地标跟随拖动方向，比例尺保持不变 |
| 俯仰 | 下拖更接近俯视，上拖更接近水平。范围为 7° 至 90° |
| 自由平移 | Shift 加左键拖动，或右键拖动。平铺时直接拖动 |
| 缩放 | 滚轮向上放大、向下缩小，也可点「＋」「－」 |
| 聚焦 | 点地名居中，保留缩放，再点退出。地名可整体隐藏和恢复 |
| 切换视角 | M 切换平铺和立体，R 复位，「环绕」开启或暂停自动旋转 |

## 可靠性与适用范围

几何起伏来自高程网格或标定后的等高线。冰雪和河道识别用于辅助划分覆盖范围，须结合观测条件核对。跨地区复测中，完整模型在 12 幅冰雪图上的平均交并比为 89.02%，28 幅综合为 91.68%。这些数值依赖相应的遥感输入，不代表任意一张图片都能得到相同结果。

[测试环境与限制](docs/TESTS.md) · [模型评估方法](skills/contour-to-3d/references/season.md) · [素材出处和使用条件](docs/SOURCES.md)

适合展览、汇报、教学和地形粗模。涉及测绘、工程或导航时，请使用相应的专业数据和方法。

## 许可与品牌

原创程序代码和技能指令采用 [Apache 2.0](LICENSE)。[品牌及素材使用说明](RIGHTS.md)另列项目名称、图标、模型权重、地图和影像的使用范围。分发时保留 [NOTICE](NOTICE) 和相关第三方署名。
