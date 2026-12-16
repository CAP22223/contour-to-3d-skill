# 在 DeepSeek Harness 安装

Windows x64 用户在目标项目打开 DSH，发送以下两行。

```text
帮我安装
https://github.com/CAP22223/contour-to-3d-skill
```

## 给执行安装的 Agent

默认安装 Win64 两版。目标是**发出请求的项目根目录**，即使仓库下载在子目录中也不改变目标。无需管理员权限。不要把仓库的 Python 源码目录当成 Windows 完整版。

在用户项目中运行已检查的 [install.ps1](install.ps1)。示例假设仓库位于当前项目的 `contour-to-3d-skill` 子目录。若仓库下载成 ZIP，请按实际解压位置调整脚本路径。

```powershell
$project = (Get-Location).Path
& .\contour-to-3d-skill\install.ps1 -ProjectRoot $project
```

安装器默认取 v1.0.0，按下表核验 SHA-256，运行内置的双水面示例，成功后才将技能放进项目目录。可选 `-Edition Full`、`-Edition Lite` 或 `-PackageDirectory <本地发行包目录>`。重复安装保留已有版本，文件冲突时停止。不要更改脚本执行策略、关闭证书校验或覆盖已有文件。

## 无法运行安装脚本时

用允许的 HTTPS 下载工具取得下列官方 ZIP。PowerShell 原生下载失败时，安装器也可使用机器上已有的 Node 或 Python 下载。两个技能的运行都不需要外部 Python、Blender 或 CUDA。

| 文件 | SHA-256 |
| --- | --- |
| [contour-to-3d-Win64.zip](https://github.com/CAP22223/contour-to-3d-skill/releases/download/v1.0.0/contour-to-3d-Win64.zip) | `b5f70fb3b5e6cf15d0a675e052a8527ea2c6eef131cbaa4e0a608a22a00b4205` |
| [contour-to-3d-lite-Win64.zip](https://github.com/CAP22223/contour-to-3d-skill/releases/download/v1.0.0/contour-to-3d-lite-Win64.zip) | `5ad989dee9203c0f1d87a3fb9a91bfb3e98f53bde6dee793c62ccab351f067cb` |

1. 使用 `Get-FileHash -Algorithm SHA256` 等工具核对两个文件。校验不符时停止，不执行文件。
2. 每个 ZIP 已含一层同名目录。先解压到项目内独立临时目录，确认 `terrain.exe`、`SKILL.md` 和示例齐全，完整版还需 `runtime/python311.dll`。在各自目录使用 `terrain.exe build examples/water/project.json -o <新目录>` 测试。确认生成网页、GLB 和包含 3 处地名的报告。
3. 将两个完整目录放入项目的 `.dsh/skills/` 下，保持下面的层级。若有同名文件夹，先保留，向用户说明情况。

```text
.dsh/skills/
├─ contour-to-3d/
│  ├─ SKILL.md
│  ├─ terrain.exe
│  └─ runtime/python311.dll
└─ contour-to-3d-lite/
   ├─ SKILL.md
   └─ terrain.exe
```

## 检查是否注册

从当前项目的 DSH 技能列表分别加载 `contour-to-3d` 与 `contour-to-3d-lite`，核对技能路径。可在同项目新会话里说「用地形技能把自带的双水面示例做成离线网页」，无需提供文件路径。只下载仓库或只生成示例，还不能证明已完成注册。

## Windows x64 quick start

For an installation request in DSH, run the reviewed `install.ps1` with `-ProjectRoot` pointing to the original user workspace. Both portable Win64 releases are installed under the project's `.dsh/skills/` by default. Verify both names in DSH's skill list. If scripts are unavailable, verify the two ZIPs above, extract their top-level directories into the same location without overwriting files, and check discovery. Other agents may use their own skill directories.
