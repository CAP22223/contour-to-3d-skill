# Installing Contour to 3D in DeepSeek Harness (DSH)

## Windows x64 · 收到「帮我安装」和本仓库链接时

默认给当前 DSH 用户安装 **完整版与轻量版**，其他项目也能发现。仅在用户要求时限定到某个项目或单一版本。安装使用 GitHub Releases 的 Win64 免依赖包，仓库内的 Python 源码供开发使用。只读或编辑本仓库时无须执行安装。

1. 阅读 [INSTALL.md](INSTALL.md) 和 [install.ps1](install.ps1)。在允许执行命令的环境中直接调用实际下载位置的脚本。用户级安装不传 `-ProjectRoot`，不给原生程序附加输出管道。
   ```powershell
   & .\contour-to-3d-skill\install.ps1
   ```
2. 脚本按 `DSH_HOME` 或默认的 `~/.dsh` 定位用户目录，下载约 120 MiB，校验两个 ZIP 的 SHA-256，试跑双水面示例后注册。单装一版可加 `-Edition Lite` 或 `-Edition Full`。只有明确要求项目安装时才加 `-Scope Project -ProjectRoot <用户原项目根目录>`。
3. 如 DSH 限制写入用户技能目录，按客户端流程申请该路径的授权。无法获得授权时说明限制及手动安装方法，不静默改成项目安装。不要修改系统策略、设置全局环境变量、安装外部运行库或覆盖同名文件。脚本不可用时按 [INSTALL.md](INSTALL.md) 验证并手动解包。
4. 分别用 DSH 技能工具加载 `contour-to-3d`、`contour-to-3d-lite`，核对返回路径和安装目录。项目同名技能优先，遇到旧副本须说明，保留原文件。报告实际安装范围与验证结果。仅磁盘安装成功时，不声称 DSH 已加载或已在其他项目验证。

## Other hosts

Use the host's documented skill directory. Do not install into DSH for a different host. Only install on request. See [INSTALL.md](INSTALL.md) for verified Win64 packages and scope options.
