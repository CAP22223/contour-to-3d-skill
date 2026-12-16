# Installing Contour to 3D in DeepSeek Harness (DSH)

## Windows x64 · 用户发来「帮我安装」和仓库链接时

这是两个 Agent 技能。默认把 **Win64 完整版和轻量版** 都装到用户当前项目的 `.dsh/skills/`，仅在用户指定时单装一版。下载仓库只是取得安装器。`skills/` 里的 Python 源码用于开发，Windows 安装请用 Releases 的两个独立包。

1. 记住收到请求时的项目根目录。仅在用户请求安装、允许本机运行命令时，检查并运行仓库根目录的 [install.ps1](install.ps1)。保持当前目录为用户项目，传入项目根目录。在 DSH 的 PowerShell 工具中直接调用，不给原生程序加输出管道或重定向。把下面的仓库目录替换成实际下载位置。
   ```powershell
   $project = (Get-Location).Path
   & .\contour-to-3d-skill\install.ps1 -ProjectRoot $project
   ```
2. 脚本从 GitHub 下载两份固定版本的 ZIP，验证 SHA-256，试跑双水面示例后注册。两个包共约 119 MiB，给下载和测试预留充足时间。只装一版可加 `-Edition Lite` 或 `-Edition Full`。不要改全局设置、覆盖同名目录或安装 Python 依赖。脚本不可用时按 [INSTALL.md](INSTALL.md) 手动解包到相同位置。
3. 用 DSH 的技能工具分别加载 `contour-to-3d` 和 `contour-to-3d-lite`，确认返回的是当前项目路径，每个目录都有 `SKILL.md` 和 `terrain.exe`，完整版有 `runtime/python311.dll`。报告实际完成的步骤。客户端暂未刷新时，明确告知尚未确认自动发现。

## Other hosts

Use the host's documented skill directory. Do not change global settings to install a project skill. The Win64 downloads are portable. See [INSTALL.md](INSTALL.md) for the package URLs, checksums and manual steps. For a request to read or edit the repository, do not install anything unless asked.
