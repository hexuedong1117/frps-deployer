using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace FrpsDeployer
{
    public class Deployer
    {
        private readonly Action<string> _log;
        private readonly Action<int> _progress;

        public Deployer(Action<string> log, Action<int> progress)
        {
            _log = log ?? delegate { };
            _progress = progress ?? delegate { };
        }

        public DeploymentResult Deploy(SshCredentials credentials, RemoteInfo info, DeployOptions options)
        {
            if (info == null) throw new InvalidOperationException("请先测试连接并识别服务器环境");
            if (!info.IsRoot) throw new InvalidOperationException("当前版本要求使用 root 账号部署");
            if (!info.HasSystemd) throw new InvalidOperationException("服务器没有 systemd，当前版本只支持 systemd 系统");
            if (!RemoteInfo.IsSupportedOsId(info.OsId))
                throw new InvalidOperationException("暂不支持该发行版：" + info.OsDisplay + "（支持 Ubuntu/Debian/CentOS/Rocky/Alibaba Cloud Linux）");
            if (string.IsNullOrEmpty(info.Arch))
                throw new InvalidOperationException("暂不支持该 CPU 架构：" + info.ArchRaw);

            ValidateOptions(options);

            string workId = Guid.NewGuid().ToString("N").Substring(0, 8);
            string remoteDir = "/tmp/frps-deploy-" + workId;
            string archiveName = string.Format("frp_{0}_linux_{1}.tar.gz", options.FrpVersion, info.Arch);
            string localArchive = Path.Combine(Storage.CacheDir, archiveName);
            string remoteArchive = remoteDir + "/" + archiveName;
            string remoteConfig = remoteDir + "/frps.toml";
            string remoteScript = remoteDir + "/install.sh";

            SshRunner runner = new SshRunner(credentials);
            DeploymentResult result = new DeploymentResult();
            try
            {
                _log("正在连接 SSH ...");
                runner.Connect();
                _log("SSH 已连接，主机密钥指纹：" + runner.Fingerprint);
                _progress(5);
                if (!runner.IsConnected) throw new InvalidOperationException("SSH 连接失败");

                EnsureLocalArchive(options, info.Arch, localArchive);
                _progress(35);

                string toml = BuildToml(options).Replace("\r\n", "\n");
                string script = BuildInstallScript().Replace("\r\n", "\n").Replace("\r", "\n");
                string mkdir = "mkdir -p " + ShellQuote(remoteDir) + " && chmod 700 " + ShellQuote(remoteDir);
                CommandResult m = runner.Run(mkdir, 20000);
                if (!m.Success) throw new InvalidOperationException("无法创建远程临时目录：" + SshRunner.FirstNonEmpty(m.Error, m.Output));

                _log("正在上传 frps 安装包（" + FormatSize(new FileInfo(localArchive).Length) + "）...");
                runner.Upload(localArchive, remoteArchive, delegate(long current, long total)
                {
                    if (total > 0)
                    {
                        int p = 35 + (int)(current * 25 / total);
                        _progress(p);
                    }
                });
                _log("正在上传配置和安装脚本...");
                runner.UploadText(toml, remoteConfig);
                runner.UploadText(script, remoteScript);
                CommandResult chmod = runner.Run("chmod 600 " + ShellQuote(remoteConfig) + " && chmod 700 " + ShellQuote(remoteScript), 20000);
                if (!chmod.Success) throw new InvalidOperationException("无法设置远程临时文件权限：" + chmod.Error);
                _progress(65);

                _log("开始安装：备份旧配置、创建 frp 用户、写入 systemd 服务...");
                string command = "bash " + ShellQuote(remoteScript) + " " + ShellQuote(remoteArchive) + " " + ShellQuote(remoteConfig);
                CommandResult install = runner.Run(command, 240000);
                if (!string.IsNullOrEmpty(install.Output)) _log(install.Output.Trim());
                if (!string.IsNullOrEmpty(install.Error)) _log(install.Error.Trim());
                if (!install.Success)
                {
                    result.Success = false;
                    result.Message = "安装脚本执行失败，已尝试回滚";
                    result.ServiceStatus = runner.GetServiceStatus();
                    return result;
                }
                _progress(88);

                _log("安装脚本执行完成，正在检查服务状态...");
                result.ServiceStatus = runner.GetServiceStatus();
                _log("systemd 状态：" + FirstLine(result.ServiceStatus));
                result.PortReachable = runner.TestTcpPort(credentials.Host, options.BindPort, 6000);
                if (result.PortReachable)
                {
                    _log("公网端口 " + options.BindPort + " 可达。");
                }
                else
                {
                    _log("警告：公网端口 " + options.BindPort + " 当前不可达。请检查云服务器安全组和系统防火墙。");
                }
                result.Success = true;
                result.Message = result.PortReachable
                    ? "frps 部署成功，公网端口可达"
                    : "frps 已部署，但公网端口暂不可达，请检查安全组/防火墙";
                result.DashboardCommand = BuildDashboardCommand(credentials, options);
                _progress(100);
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = ex.Message;
                try { result.ServiceStatus = runner.GetServiceStatus(); } catch { }
                _log("部署失败：" + ex.Message);
                return result;
            }
            finally
            {
                try
                {
                    if (runner.IsConnected)
                    {
                        runner.Run("rm -rf " + ShellQuote(remoteDir), 20000);
                    }
                }
                catch { }
                runner.Dispose();
            }
        }

        private void EnsureLocalArchive(DeployOptions options, string arch, string localArchive)
        {
            Directory.CreateDirectory(Storage.CacheDir);
            if (File.Exists(localArchive) && new FileInfo(localArchive).Length > 500 * 1024)
            {
                _log("使用本地缓存：" + localArchive);
                return;
            }
            if (File.Exists(localArchive)) File.Delete(localArchive);

            string url = options.BuildDownloadUrl(arch);
            _log("正在下载 " + url);
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            using (WebClient client = new WebClient())
            {
                client.Headers.Add("User-Agent", "FrpsDeployer/1.0");
                int last = -1;
                client.DownloadProgressChanged += delegate(object sender, DownloadProgressChangedEventArgs e)
                {
                    int p = 5 + e.ProgressPercentage * 28 / 100;
                    if (p != last)
                    {
                        last = p;
                        _progress(p);
                    }
                };
                try
                {
                    client.DownloadFile(new Uri(url), localArchive);
                }
                catch (Exception ex)
                {
                    if (File.Exists(localArchive)) File.Delete(localArchive);
                    throw new InvalidOperationException("下载 frp 安装包失败：" + ex.Message
                        + "。可在“下载源”中选择国内镜像，或填写自定义 URL。");
                }
            }
            if (!File.Exists(localArchive) || new FileInfo(localArchive).Length < 500 * 1024)
            {
                if (File.Exists(localArchive)) File.Delete(localArchive);
                throw new InvalidOperationException("下载的 frp 安装包不完整，请更换下载源后重试");
            }
        }

        private static void ValidateOptions(DeployOptions o)
        {
            if (string.IsNullOrEmpty(o.FrpVersion) || !System.Text.RegularExpressions.Regex.IsMatch(o.FrpVersion, @"^[0-9]+\.[0-9]+\.[0-9]+$"))
                throw new InvalidOperationException("frp 版本号格式应为 0.61.2");
            if (o.BindPort < 1 || o.BindPort > 65535) throw new InvalidOperationException("frps 绑定端口无效");
            if (o.DashboardPort < 1 || o.DashboardPort > 65535) throw new InvalidOperationException("面板端口无效");
            if (o.BindPort == o.DashboardPort) throw new InvalidOperationException("frps 绑定端口和面板端口不能相同");
            if (string.IsNullOrEmpty(o.Token) || o.Token.Length < 16) throw new InvalidOperationException("Token 至少 16 位");
            if (string.IsNullOrEmpty(o.DashboardUser)) throw new InvalidOperationException("面板用户名不能为空");
            if (string.IsNullOrEmpty(o.DashboardPassword) || o.DashboardPassword.Length < 8) throw new InvalidOperationException("面板密码至少 8 位");
            if (ContainsControl(o.Token) || ContainsControl(o.DashboardPassword) || ContainsControl(o.DashboardUser))
                throw new InvalidOperationException("Token、面板用户名和密码不能包含换行或控制字符");
        }

        private static bool ContainsControl(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
            {
                if (c == '\r' || c == '\n' || char.IsControl(c)) return true;
            }
            return false;
        }

        private static string BuildToml(DeployOptions o)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("bindAddr = \"0.0.0.0\"");
            sb.AppendLine("bindPort = " + o.BindPort.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine();
            sb.AppendLine("auth.method = \"token\"");
            sb.AppendLine("auth.token = " + TomlString(o.Token));
            sb.AppendLine();
            sb.AppendLine("# 面板只监听服务器本机，建议通过 SSH 隧道访问");
            sb.AppendLine("webServer.addr = \"127.0.0.1\"");
            sb.AppendLine("webServer.port = " + o.DashboardPort.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine("webServer.user = " + TomlString(o.DashboardUser));
            sb.AppendLine("webServer.password = " + TomlString(o.DashboardPassword));
            sb.AppendLine();
            sb.AppendLine("log.to = \"/var/log/frp/frps.log\"");
            sb.AppendLine("log.level = \"info\"");
            sb.AppendLine("log.maxDays = 7");
            return sb.ToString();
        }

        private static string TomlString(string s)
        {
            if (s == null) s = "";
            return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        private static string BuildInstallScript()
        {
            return @"#!/usr/bin/env bash
set -Eeuo pipefail
umask 022

ARCHIVE=""$1""
CONFIG=""$2""
BIN=""/usr/local/bin/frps""
CFG_DIR=""/etc/frp""
CFG=""/etc/frp/frps.toml""
SERVICE=""/etc/systemd/system/frps.service""
BACKUP=""/var/backups/frps-deploy-$(date +%Y%m%d-%H%M%S)""
EXTRACT=""/tmp/frps-extract-$$""

if [ ""$(id -u)"" -ne 0 ]; then
  echo ""错误：必须使用 root 部署""
  exit 1
fi
if ! command -v systemctl >/dev/null 2>&1; then
  echo ""错误：当前系统没有 systemd""
  exit 1
fi
if [ ! -s ""$ARCHIVE"" ] || [ ! -s ""$CONFIG"" ]; then
  echo ""错误：安装包或配置文件不存在""
  exit 1
fi

log() { echo ""[frps-deploy] $*""; }

rollback_done=0
rollback() {
  if [ ""$rollback_done"" -eq 1 ]; then return 0; fi
  rollback_done=1
  log ""开始回滚...""
  systemctl stop frps >/dev/null 2>&1 || true
  if [ -f ""$BACKUP/frps"" ]; then
    install -m 0755 ""$BACKUP/frps"" ""$BIN"" || true
  else
    rm -f ""$BIN"" || true
  fi
  if [ -f ""$BACKUP/frps.toml"" ]; then
    mkdir -p ""$CFG_DIR""
    install -m 0640 -o root -g frp ""$BACKUP/frps.toml"" ""$CFG"" || true
  else
    rm -f ""$CFG"" || true
  fi
  if [ -f ""$BACKUP/frps.service"" ]; then
    cp -a ""$BACKUP/frps.service"" ""$SERVICE"" || true
    systemctl daemon-reload >/dev/null 2>&1 || true
    systemctl restart frps >/dev/null 2>&1 || true
  else
    rm -f ""$SERVICE"" || true
    systemctl daemon-reload >/dev/null 2>&1 || true
  fi
  log ""回滚完成；旧服务（如果存在）已尝试恢复。""
}

on_error() {
  code=$?
  echo ""[frps-deploy] 安装过程中发生错误（退出码 $code）""
  rollback
  exit $code
}
trap on_error ERR

log ""备份旧文件到 $BACKUP""
mkdir -p ""$BACKUP""
if [ -f ""$CFG"" ]; then cp -a ""$CFG"" ""$BACKUP/frps.toml""; fi
if [ -f ""$SERVICE"" ]; then cp -a ""$SERVICE"" ""$BACKUP/frps.service""; fi
if [ -f ""$BIN"" ]; then cp -a ""$BIN"" ""$BACKUP/frps""; fi

if ! getent group frp >/dev/null 2>&1; then
  groupadd --system frp
fi
if ! id frp >/dev/null 2>&1; then
  useradd --system --gid frp --home-dir /var/lib/frp --no-create-home --shell /usr/sbin/nologin frp
fi
mkdir -p ""$CFG_DIR"" /var/lib/frp /var/log/frp
chown -R frp:frp /var/lib/frp /var/log/frp

log ""停止旧服务（如存在）""
systemctl stop frps >/dev/null 2>&1 || true

log ""解压 frps""
rm -rf ""$EXTRACT""
mkdir -p ""$EXTRACT""
tar -xzf ""$ARCHIVE"" -C ""$EXTRACT""
SRC=""$(find ""$EXTRACT"" -maxdepth 2 -type f -name frps | head -n 1)""
if [ -z ""$SRC"" ]; then
  echo ""错误：安装包中找不到 frps""
  exit 1
fi
install -m 0755 ""$SRC"" ""$BIN""

log ""写入配置""
install -m 0640 -o root -g frp ""$CONFIG"" ""$CFG""

log ""校验配置""
if ! ""$BIN"" verify -c ""$CFG"" >/tmp/frps-verify.log 2>&1; then
  if grep -qiE ""unknown command|flag provided but not defined"" /tmp/frps-verify.log; then
    log ""当前 frps 不支持 verify，跳过配置校验""
  else
    cat /tmp/frps-verify.log || true
    echo ""错误：frps 配置校验失败""
    exit 1
  fi
fi

log ""写入 systemd 服务""
cat > ""$SERVICE"" <<'UNIT'
[Unit]
Description=frp server (frps)
Documentation=https://github.com/fatedier/frp
After=network-online.target
Wants=network-online.target

[Service]
Type=simple
User=frp
Group=frp
ExecStart=/usr/local/bin/frps -c /etc/frp/frps.toml
Restart=on-failure
RestartSec=5s
LimitNOFILE=1048576
NoNewPrivileges=true
PrivateTmp=true
ProtectSystem=full
ProtectHome=true

[Install]
WantedBy=multi-user.target
UNIT

systemctl daemon-reload
systemctl enable frps >/dev/null
log ""启动 frps""
systemctl restart frps
sleep 2
if ! systemctl is-active --quiet frps; then
  echo ""错误：frps 启动失败，最近日志：""
  journalctl -u frps -n 80 --no-pager || true
  rollback
  exit 1
fi

trap - ERR
rm -rf ""$EXTRACT"" /tmp/frps-verify.log
log ""部署成功，frps 已运行""
if command -v ufw >/dev/null 2>&1; then
  echo ""[frps-deploy] 检测到 ufw；如公网端口不通，请检查 ufw 规则。""
fi
if command -v firewall-cmd >/dev/null 2>&1; then
  echo ""[frps-deploy] 检测到 firewalld；如公网端口不通，请检查 firewalld 规则。""
fi
echo ""[frps-deploy] 别忘了在云厂商安全组放行 frps 绑定端口。""
";
        }

        private static string BuildDashboardCommand(SshCredentials c, DeployOptions o)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "ssh -p {0} -L {1}:127.0.0.1:{1} {2}@{3}",
                c.Port, o.DashboardPort, c.User, c.Host);
        }

        private static string ShellQuote(string s)
        {
            return "'" + (s ?? "").Replace("'", "'\\''") + "'";
        }

        private static string FirstLine(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int i = s.IndexOfAny(new char[] { '\r', '\n' });
            return i < 0 ? s : s.Substring(0, i);
        }

        private static string FormatSize(long bytes)
        {
            if (bytes >= 1024 * 1024) return (bytes / 1024.0 / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
            return (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KB";
        }
    }
}
