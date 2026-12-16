# 使用与验证记录

本轮在 Windows x64 上验证。交互检查由 Edge 159 离线执行，覆盖正常 WebGL 路径和关闭 WebGL 后的软件渲染路径。浏览器自动化使用 Playwright。生成文件和观看网页不需要安装测试框架。

## Agent 调用

在本机 DeepSeek Harness 的 headless 会话中，给出技能位置与输入项目，由 Agent 自行读取 `SKILL.md` 并执行对应构建工具。两套安装包逐项核对了实际测试目录中的文件内容。没有测试客户端能否自动发现未指定路径的技能。

| DSH 调用 | 输入 | 结果 |
| --- | --- | --- |
| 完整版 | 双水面合成岛 | 3 个双语标注，海面 0 米，湖面 160 米 |
| 轻量版 | 同一合成岛 | [可交互结果](water.html)，保留相同标注和水位 |
| 完整版 | 圣托里尼高程与卫星贴图 | 5 个双语地名，753 行 × 693 列 |
| 轻量版 | 圣托里尼高程与卫星贴图 | [可交互结果](index.html)，5 个双语地名，753 行 × 693 列 |

这四份结果分别用两种渲染路径复验。两版使用相同的圣托里尼输入。默认白色界面、深色标题、蓝色控件、侧边地名卡片及其定位线，五组双语地名均逐个点选核对。DSH 实际完成了构建和结果核对，浏览器操作由独立测试完成。其他 Agent 的兼容性需在各自的执行环境验证。

## 怎么检查方向

1. 打开新生成的 HTML，按 R。找到靠近自己一侧的地面标记，观察小圆点。标签文字可能自动换边。
2. 左键短距离向右拖，确认近侧的点也向右。往左拖，确认点向左。继续沿同一方向分次拖动，方位角可转满 360°。
3. 下拖提高俯视角，上拖降低。按住 Shift 平移，并试一次右键平移。此时不应改变方位角。
4. 上滚放大，下滚缩小，再点加减号。逐一点击地名，核对位置和聚焦。验证地名隐藏与恢复、M 平铺、自动环绕和 R 复位。

对带有近侧与远侧控制点的合成网格，初始近侧点的屏幕横坐标为 660 像素。右拖 68 像素后为 741.12，随后向左拖 136 像素后为 578.88，反向恢复到 660。两个 Win64 版本结果一致。横坐标随视口改变，测试检查位移方向和复位偏差。

## 复验源码

在仓库根目录运行以下命令。Python 3.11 已实测，地形核心、标注、路由及覆盖层相关测试共 37 项。

```shell
python -m pip install -r skills/contour-to-3d/requirements.txt onnxruntime
python -m unittest discover -s skills/contour-to-3d/tests -p "test_*.py"
python skills/contour-to-3d/scripts/terrain.py build skills/contour-to-3d/examples/cone/raster.json -o output/cone
```

Windows 上已装 Edge 时，可另行测试鼠标与模拟触屏输入。

```powershell
python -m pip install playwright
python tools/test_viewer.py skills/contour-to-3d skills/contour-to-3d-lite
```

地形输入和结果应放在当前 Agent 允许读写的项目范围内。本机一次跨工作区测试遇到写入拒绝，在同一工作区的新目录复验通过。避免用同名旧网页测试新版本。若页面显示轻量 3D，请先用较小网格确认交互，再比较硬件渲染的效果。
