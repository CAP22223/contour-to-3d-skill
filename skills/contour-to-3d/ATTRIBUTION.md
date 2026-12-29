# 文件归属与组件范围

两版包根目录均保留相同的 [LICENSE](./LICENSE)、[NOTICE](./NOTICE) 和 [RIGHTS.md](./RIGHTS.md)。原创代码、查看器及技能指令适用项目所附 Apache 2.0。名称、图标、模型参数、示例地图及第三方数据按各自说明使用。生成网页应保留其中的数据来源和查看器许可。

| 位置 | 范围 |
| --- | --- |
| 轻量版 `licenses/NOTICE.txt` | 轻量引擎、两组量化网络及该版示例。冰川示例在 `examples/ice`。 |
| 完整版 `licenses-grid/NOTICE.txt` | 其中有关 Lite 原生引擎的说明适用于 `terrain-grid.exe` 组件。该文件与轻量版 `terrain.exe` 二进制相同。有关 Lite 运行条件、模型数量和示例路径的文字仅描述 Lite 发行形态。 |
| 完整版 `runtime/` | 随包运行环境含 Python 及第三方组件。相应说明在运行库和各组件许可、元数据目录。 |
| 完整版模型及示例 | 模型参数包括 10 份 ONNX 和 1 份 NPZ。冰川示例使用 `examples/mendenhall`，随附观测文件 `observations.npz`。地图、遥感与地名来源见各示例数据中的署名。 |

本文用于澄清两版范围。原始第三方署名和各项许可全文仍保留在各自压缩包中。

## 完整版运行库与启动器

| 组件 | 对应文件及说明 |
| --- | --- |
| Windows 启动器 | 完整版的 `terrain.exe` 和 `地形工坊.exe` 使用 [distlib 0.3.8](https://pypi.org/project/distlib/0.3.8/) 的 Simple Launcher 1.1.0.14 源码，以 Zig 0.13.0 重新编译。版本、图标和应用清单沿用上游发布物。使用 Windows 10/11 x64 自带的 UCRT。许可及署名见 `runtime/licenses/distlib.txt`、`runtime/licenses/distlib-launcher-BSD.txt` 和 `licenses-grid/mingw.txt`。 |
| OpenSSL 3.0.13 | Python 运行库的 libssl 与 libcrypto，见 `runtime/licenses/openssl-3.0.13/`。 |
| FlatBuffers 25.12.19 | Python 模块对应的 Apache 2.0 许可原文见 `runtime/licenses/flatbuffers-25.12.19/LICENSE.txt`。 |
| pyproj 3.7.2 | `runtime/packages/pyproj.libs/` 中的原生组件版本与原文索引见 `licenses-pyproj/NOTICE.txt`，含 PROJ 9.5.1、SQLite 3.49.0、libjpeg-turbo、libcurl、liblzma、LibTIFF、zlib 及微软运行库说明。 |
| CPython 使用的 SQLite | `runtime/DLLs/sqlite3.dll` 的源码标识对应 [SQLite 3.45.1](https://sqlite.org/releaselog/3_45_1.html)，与 pyproj 的副本分开。参见 [SQLite 版权说明](https://sqlite.org/copyright.html)。 |
| zstandard 0.26.0 | Python 封装保留自身许可。同版发行源码内置 libzstd 1.6.0，其许可与附加署名见 `runtime/licenses/libzstd-1.6.0-LICENSE.txt` 及 `libzstd-1.6.0-NOTICES.txt`。 |
| Microsoft Visual C++ | 六个运行库文件由安装器从四份经校验的原始安装物中按需提取，未包含在分发包内。来源和哈希见 runtime-reference.md。 |

此处仅列对应的随包组件。第三方条款以各自的原始文件为准。
