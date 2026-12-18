# 维护两版共用的三维网页

交付给使用者的仍是独立 HTML。Node、压缩器和下列测试工具仅供开发者使用。命令在仓库根目录执行。

## 源文件

- `app.js` 定义装配顺序。构建器在对应的词法作用域展开 `// @include`，同一模块只能引入一次。`core/profile.full.js` 和 `core/profile.lite.js` 保留两版差异。
- `shell.html` 管理界面和样式。`core/` 负责地形数据、相机和保存。`render/` 负责 WebGL、软件绘制和深度测试。
- `city/` 负责地图证据、建筑和地标。`models/` 负责工作台与导入。`tools/` 负责测距、框选与画笔。
- `routes/clock.js`、`timetable.js`、`commands.js` 分别维护时刻计算、排期面板和路线指令。
- `agent/` 负责会话、握手、操作分发和回执。两版的 `assets/viewer.html` 都由这些源文件生成。请把修改留在源文件中。

## 修改和验证网页

```powershell
npm install --prefix viewer --ignore-scripts --no-audit --no-fund --no-package-lock
node viewer/build.cjs
node viewer/build.cjs --check
```

构建器核对 Terser 5.43.1 的 bundle 摘要。离线构建可以将 `CT3_TERSER` 指向校验匹配的 `bundle.min.js`。检查命令在内存中生成模板，按字节比较两版产物。

## 本机连接协议

2.1 的 `ct3-bridge` 元数据声明协议 1 和能力 `live regions layers`。控制器在随机路径的本机端口上等待网页发出同源 `POST hello/1`，双方确认后才发送操作。无元数据的 2.0 网页沿用旧检查。未知协议会停止连接。地图证据保存在独立的 JSON 元素 `ct3Evidence`，另存时一并写出。

每个页面一次处理一条操作。若确认失败，网页只重试发送回执。遇到 `Unconfirmed`，在同一会话中运行 `map-check.exe -Receipt <网页文件> <12位编号>`。返回 0 表示成功，3 表示待确认。返回 2 时查看消息，区分拒绝和记录不存在。控制器暂存最近 16 条已交付操作的结果。等待期间未交付、记录过期或会话关闭时，请核对页面现状，避免重复写入。回执确认操作已处理，后台标签页的实际绘制可能稍晚。

## 构建与验收 Win64

在独立开发目录操作。根目录 `VERSION` 是版本号来源。`tools/sync_release.py --sync` 生成版别目录中的版本文件和 C++ 头。修改原生渲染器或版本后，按 [Lite 构建说明](../skills/contour-to-3d-lite/src/BUILD.md) 编译，然后执行 `python tools/sync_release.py --grid` 复制渲染器并更新控制器的摘要。用 [Windows 工作流](../.github/workflows/windows-install.yml) 中的顺序重建 C# 控制器，复制到两个 Skill 目录。

打包使用 CPython 3.11。预先把官方 2.0.0 的两份 Win64 ZIP 放进独立的 base 目录，工具会核对固定摘要，复用未改动的依赖和权重。它会更新工作树及输出目录的安装清单，仅用于本地构建。不要将未发布版本的清单单独推送。

```powershell
python -m pip install zopfli==0.4.3 numpy playwright
python tools/sync_release.py --package .\base .\output\release
.\tools\test_install.ps1 -PackageDirectory .\output\release
python -u tools/test_live.py .\output\release
```

测试机需装 Edge。双版测试会从 ZIP 解压到隔离位置，用真实控制器和浏览器验证地形生成、旧页面、新协议、回执延迟、建筑更新、地标精建、排期、离线重开、两种渲染路径下的相机和遮挡。伦敦夹具取自仓库既有公开示例，仅复用地图数据。测试不会调用付费 Agent，服务端推理耗时需另做真实会话验证。
