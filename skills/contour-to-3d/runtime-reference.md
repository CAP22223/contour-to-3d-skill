# 完整版 2.2 · 运行库来源

完整安装需要四份原始依赖包，共 32,100,082 字节。仅第一次安装完整版需要。轻量版和课堂网页不使用这些文件。

- 已有全部原件时，将四个原包放在同一目录，不解压。将安装命令附加 `-RuntimeDirectory "原包目录"`，全程无需联网。
- 如需从下列上游地址下载，安装命令附加 `-FetchRuntime`。两项同时指定时优先采用本地原件，只下载缺少的原件。本地文件存在但校验失败时终止。
- 安装器先校验原始归档，再校验其中的六个指定文件。安装仅写入当前项目，不改动 Windows 系统或全局运行库。请勿打包转交已经安装完成的目录。

## 原件与下载链接

- [python-3.11.9-embed-amd64.zip](https://www.python.org/ftp/python/3.11.9/python-3.11.9-embed-amd64.zip)
  SHA-256 `009d6bf7e3b2ddca3d784fa09f90fe54336d5b60f0e0f305c37f400bf83cfd3b`
- [msvc_runtime-14.44.35112-cp311-cp311-win_amd64.whl](https://files.pythonhosted.org/packages/ce/92/5a10262c2a489d5854f96d69e287923d6f720c4935dd26634deb7a5426e9/msvc_runtime-14.44.35112-cp311-cp311-win_amd64.whl)
  SHA-256 `aba7fbe71897d25ed53fbb7f391e9f50289378a8a9ae218ba18530c663448391`
- [numpy-2.4.6-cp311-cp311-win_amd64.whl](https://files.pythonhosted.org/packages/c5/31/7fc6239c12bce7e931463251cca4426c465e1876ba3cc785402ef4dd8f4e/numpy-2.4.6-cp311-cp311-win_amd64.whl)
  SHA-256 `1e254a00cdf42b1e4d5b3d68d33af63268d41340d8885df2ab6470f2e1500147`
- [pyproj-3.7.2-cp311-cp311-win_amd64.whl](https://files.pythonhosted.org/packages/79/e0/b95584605cec9ed50b7ebaf7975d1c4ddeec5a86b7a20554ed8b60042bd7/pyproj-3.7.2-cp311-cp311-win_amd64.whl)
  SHA-256 `0b7cb633565129677b2a183c4d807c727d1c736fcb0568a12299383056e67433`

## 组件说明

NumPy 与 pyproj 都依赖各自带版本散列名称的 DLL，单独安装系统 Visual C++ 环境不能替代这两个导入项。四份上游归档的内容及适用条款由各自发布方提供。[微软运行库说明](https://learn.microsoft.com/en-us/cpp/windows/latest-supported-vc-redist?view=msvc-170)和[Visual Studio 2022 分发清单](https://learn.microsoft.com/en-us/visualstudio/releases/2022/redistribution)列明相关条件。来源比对不代替发布者核实授权。
