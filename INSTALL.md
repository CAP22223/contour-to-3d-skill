# 在 DSH 中安装一次，跨项目使用

在 Windows x64 上打开 DeepSeek Harness，发送这两行。

```text
帮我安装
https://github.com/CAP22223/contour-to-3d-skill
```

默认安装完整版与轻量版，合计下载约 120 MiB，解压约 299 MiB。两个技能都自带运行所需文件，无需另装 Python、Blender 或 CUDA。安装时需要访问 GitHub 或提供已下载的 ZIP。生成的网页可离线观看。

## 从旧版升级

安装器会保留已有的同名目录。升级前先把自定义内容和项目另存，将旧版技能目录移到技能目录之外，再安装新版本。已保存的旧网页保留生成时的功能，需要新功能时用原项目另存一份新网页。请保留旧文件，核对地名和模型后再切换。

## 安装范围

| 用途 | 在仓库根目录运行 | 存放位置 |
| --- | --- | --- |
| 同一用户的所有 DSH 项目（默认） | `& .\install.ps1` | `~/.dsh/skills/` |
| 用户级，只装轻量版 | `& .\install.ps1 -Edition Lite` | 同上 |
| 用户级，只装完整版 | `& .\install.ps1 -Edition Full` | 同上 |
| 仅指定项目 | `& .\install.ps1 -Scope Project -ProjectRoot 'D:\My Project'` | 该项目的 `.dsh/skills/` |

- 已设置 `DSH_HOME` 时，用户级安装写入该目录下的 `skills/`。请使用绝对路径或 `~/` 开头的路径。若客户端单独配置了技能根目录，请先核对 DSH 实际使用的目录。不同 Windows 用户、设备和独立 DSH 主目录各自安装。
- 项目中的同名技能优先。已有项目版可保留，先在空项目验证用户版。想让旧项目也使用用户版时，确认无自定义修改后，把同名项目文件夹备份到技能搜索目录之外。[DSH 官方搜索顺序](https://github.com/deepseek-ai/deepseek-harness/blob/master/packages/skill/skill-filesystem/README.md#roots-and-priority)
- 脚本不会覆盖已有技能。重复执行时保留匹配的版本，文件冲突则停止。兼容旧用法，单独传 `-ProjectRoot` 仍只装入该项目。

## 安装与验证

从用户项目调用下载好的仓库时，按实际路径运行 `& .\contour-to-3d-skill\install.ps1`。脚本仅在校验通过并成功构建自带的双水面示例后放入技能目录。安装目录内每个技能都有 `SKILL.md` 和 `terrain.exe`，完整版另含 `runtime/python311.dll`。

打开另一个空项目，开启新 DSH 会话，发送「用地形技能自带的双水面示例生成离线 3D 网页」。可从技能列表分别加载 `contour-to-3d` 和 `contour-to-3d-lite`，核对路径指向同一用户目录。技能可见但不允许执行时，按 DSH 提示授权该程序和输出路径。项目级权限仍由各项目决定。

## 下载或写入受限时

- **工作区限制**　用户级安装可能触发目录授权。只授权实际所需路径。若环境不允许，可以在有权限的 PowerShell 中检查并运行脚本，或明确选择项目安装。脚本不会自行改变安装范围。
- **下载失败**　脚本会尝试系统 HTTPS 以及已有的 Node 或 Python。也可下载下表的 ZIP，运行 `& .\install.ps1 -PackageDirectory 'D:\Downloads'`。无需改变系统执行策略或关闭证书校验。
- **脚本不可用**　用 `Get-FileHash -Algorithm SHA256` 核对所选 ZIP。校验不符时停止。先解压到独立临时目录，在解压出的技能目录运行 `& .\terrain.exe build examples/water/project.json -o .\check`，确认生成网页、GLB 和含 3 处地名的报告。将已验证的技能文件夹完整放入目标 `skills/`，避免多套一层目录。已有同名文件夹时先保留。

| v2.1.0 官方下载 | SHA-256 |
| --- | --- |
| [contour-to-3d-Win64.zip](https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.1.0/contour-to-3d-Win64.zip) | `0f9e0fb8f379f3b9e86d558d63c2d58a8ff3beb2a668a8a4e9ca6b0f81e408dc` |
| [contour-to-3d-lite-Win64.zip](https://github.com/CAP22223/contour-to-3d-skill/releases/download/v2.1.0/contour-to-3d-lite-Win64.zip) | `a8b64880270b1ed9f4650373bb9448b5b9d710c5ee59c0ff2a5873e8a30201d0` |

## Windows x64 quick start

Ask DSH to install this repository, or review and run `& .\install.ps1` from the checkout. Both portable editions go into the current DSH user's `$DSH_HOME/skills` (default `~/.dsh/skills`). Verify both names in a fresh project. Project copies take precedence. To keep one workspace isolated, use `-Scope Project -ProjectRoot 'D:\My Project'`. Choose `-Edition Lite` or `-Edition Full` for one edition. If user-directory access is blocked, request permission or select project scope explicitly.
