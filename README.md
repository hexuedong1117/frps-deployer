# FrpsDeployer

Windows 端一键部署 frps 的图形工具。通过 SSH 连接 Linux 云服务器，自动识别发行版和 CPU 架构，下载对应 frp 版本，创建 systemd 服务，并生成带 Token 认证的 frps 配置。

适合没有公网 IP、但有一台带公网 IP 的 Linux 云服务器的场景：先把 frps 部署到云服务器，再让 NAS、电脑或路由器上的 frpc 连上来。

![FrpsDeployer 界面](docs/preview.png)

## 功能

- 左侧管理多台服务器配置，凭据使用 Windows DPAPI 加密保存。
- 三步向导：连接服务器 → 服务配置 → 执行部署。
- 自动识别 Ubuntu、Debian、CentOS、Rocky、AlmaLinux、RHEL、Alibaba Cloud Linux、Fedora。
- 自动识别 `amd64`、`arm64`、`arm`、`386`。
- 支持密码登录和私钥登录，支持自定义 SSH 端口。
- 支持配置 Token、frps 绑定端口、面板端口、frp 版本和下载源。
- 部署前备份旧二进制、配置和 systemd 服务到 `/var/backups/frps-deploy-<时间戳>`。
- 安装失败自动回滚，尽量保留原有 frps 服务。
- 部署完成后检查 systemd 状态和绑定端口连通性。
- 面板仅监听 `127.0.0.1`，不直接暴露到公网。

## 工作方式

```text
Windows / FrpsDeployer
        │ SSH
        ▼
Linux 云服务器
  ├─ /usr/local/bin/frps
  ├─ /etc/frp/frps.toml
  ├─ /etc/systemd/system/frps.service
  └─ frps 监听 0.0.0.0:7000
        ▲
        │ frpc
        ├─ NAS / 家里的电脑 / 路由器
        └─ 访问端设备
```

FrpsDeployer 只负责云服务器上的 **frps 服务端**。NAS 或电脑上的 **frpc 客户端** 需要单独配置；可以搭配同系列的 [P2P 隧道助手](https://github.com/hexuedong1117/p2p-tunnel-assistant) 使用。

## 支持环境

| 项目 | 要求 |
| --- | --- |
| Windows | Windows 10 / 11，x64 |
| .NET | .NET Framework 4.8.1 |
| Linux | 使用 systemd 的上述发行版 |
| 权限 | root，或可提权到 root 的账号（当前版本要求 uid=0） |
| 网络 | Windows 能 SSH 访问目标服务器 |

> 工具不会自动修改云厂商安全组或服务器防火墙。部署成功后，需要在云服务器安全组中放行 frps 的绑定端口（默认 `7000`）。

## 快速开始

1. 双击 `FrpsDeployer.exe`。
2. 点击「+ 新增服务器」，填写服务器地址、SSH 端口、root 密码或私钥。
3. 点击「测试连接」，确认识别出的系统、架构和 root 权限正确。
4. 点击「保存连接信息」。
5. 进入第 2 步，确认 frp 版本、绑定端口、Token、面板端口和面板密码。
6. 进入第 3 步，点击「开始部署」。
7. 部署完成后，在云服务器安全组放行绑定端口（默认 `7000`）。

首次连接会显示 SSH 主机密钥指纹。请与云服务器控制台或管理员提供的信息核对后再继续。

## 部署内容

| 路径 | 说明 |
| --- | --- |
| `/usr/local/bin/frps` | frps 二进制 |
| `/etc/frp/frps.toml` | frps 配置 |
| `/etc/systemd/system/frps.service` | systemd 服务 |
| `/var/log/frp/frps.log` | frps 日志 |
| `/var/backups/frps-deploy-<时间戳>` | 部署前备份 |

默认配置：

- `bindAddr = 0.0.0.0`
- `bindPort = 7000`
- Token 认证开启
- `webServer.addr = 127.0.0.1`
- 面板端口 `7500`
- 面板用户名 `admin`

面板不直接对公网开放。需要查看时，在本机建立 SSH 隧道：

```bash
ssh -p <SSH端口> -L 7500:127.0.0.1:7500 root@<服务器IP>
```

然后浏览器打开 `http://127.0.0.1:7500`。

## 安全说明

- 服务器密码和私钥使用 Windows DPAPI 加密后保存到 `%APPDATA%\FrpsDeployer\servers.json`。
- 面板只监听本机回环地址，不自动开放公网。
- 工具不会自动改安全组、iptables 或 firewalld，避免误改云服务器网络。
- 部署前会备份旧文件；安装脚本失败时回滚。
- 建议使用普通 SSH 账号配合 sudo，而不是长期使用 root 密码登录；当前版本为简化部署要求 root。
- 建议使用 SSH 密钥登录，并限制安全组来源 IP。

## 从源码构建

使用 Visual Studio 2022 的 MSBuild：

```powershell
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe' `
  .\src\FrpsDeployer.csproj /p:Configuration=Release /m:4 /v:minimal
```

依赖：

- `.NET Framework 4.8.1`
- `Renci.SshNet.dll`（NuGet 包 `SSH.NET 2020.0.2` 的 `net40` 程序集，已放在 `lib/ssh.net/`）

生成的可执行文件位于 `src/bin/Release/FrpsDeployer.exe`，运行时需要同目录的 `Renci.SshNet.dll`。

仓库的 `dist/` 已提供编译好的绿色版：

```text
dist/FrpsDeployer.exe
dist/Renci.SshNet.dll
dist/FrpsDeployer-v1.0.0-portable.zip
```

## 目录结构

```text
frps-deployer/
├─ src/
│  ├─ FrpsDeployer.csproj
│  ├─ Program.cs
│  ├─ MainForm.cs
│  ├─ Deployer.cs
│  ├─ SshRunner.cs
│  ├─ Models.cs
│  ├─ Storage.cs
│  ├─ Theme.cs
│  └─ DarkTitleBar.cs
├─ lib/
│  └─ ssh.net/                # SSH.NET 依赖
├─ dist/                      # 可直接运行的构建
├─ docs/
│  └─ preview.png
├─ THIRD_PARTY_NOTICES.md
└─ README.md
```

## 支持矩阵

| 发行版 | 状态 |
| --- | --- |
| Ubuntu 24.04 / x86_64 | 已实测通过 |
| Debian 12 / x86_64 | 已实测通过 |
| CentOS / Rocky / AlmaLinux / RHEL | 代码已适配，未在本仓库测试环境中逐一验收 |
| Alibaba Cloud Linux | 代码已适配，未在本仓库测试环境中逐一验收 |
| Fedora | 代码已适配，未在本仓库测试环境中逐一验收 |
| arm64 / arm / 386 | 代码支持架构映射，未在对应硬件上实测 |

`Ubuntu 24.04` 和 `Debian 12` 的测试包括：连接、环境识别、下载、SFTP 上传、systemd 安装、服务启动、`frps verify` 和端口监听检查。

## 已知限制

- 需要 root 权限；普通用户 + sudo 的部署方式尚未实现。
- 只支持 systemd，不支持 SysV init、OpenRC 等非 systemd 系统。
- 不会自动修改云安全组；绑定端口需要手动放行。
- 面板默认只监听 `127.0.0.1`，远程查看需要 SSH 隧道。
- 安装路径当前固定为 `/usr/local/bin/frps`，UI 中为只读展示。
- 程序没有代码签名，Windows 可能提示 SmartScreen。

## 第三方组件

- [SSH.NET](https://github.com/sshnet/SSH.NET)：MIT License，仓库内附带 `Renci.SshNet.dll`。
- [frp](https://github.com/fatedier/frp)：Apache License 2.0，部署时从 GitHub 下载对应版本的 `frps`，不随仓库分发。

详细许可见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## License

本仓库暂未附加开源许可证，默认保留所有权利。第三方组件遵循其各自许可证；如需将本项目用于分发或商业用途，请先补充合适的许可证。
