using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Renci.SshNet;
using Renci.SshNet.Common;
using Renci.SshNet.Sftp;

namespace FrpsDeployer
{
    public class SshCredentials
    {
        public string Host;
        public int Port;
        public string User;
        public string Password;
        public string KeyPath;
        public string KeyPassphrase;
        public string AuthType;
    }

    public class CommandResult
    {
        public int ExitCode;
        public string Output;
        public string Error;
        public bool Success { get { return ExitCode == 0; } }

        public CommandResult()
        {
            Output = "";
            Error = "";
            ExitCode = -1;
        }
    }

    public class SshRunner : IDisposable
    {
        private SshClient _client;
        private SftpClient _sftp;
        private SshCredentials _credentials;
        private string _fingerprint;

        public string Fingerprint { get { return _fingerprint; } }
        public bool IsConnected { get { return _client != null && _client.IsConnected; } }

        public SshRunner(SshCredentials credentials)
        {
            _credentials = credentials;
            _fingerprint = "";
        }

        private ConnectionInfo BuildConnectionInfo()
        {
            if (_credentials == null) throw new InvalidOperationException("缺少连接信息");
            if (string.IsNullOrEmpty(_credentials.Host)) throw new InvalidOperationException("服务器地址不能为空");
            if (string.IsNullOrEmpty(_credentials.User)) throw new InvalidOperationException("SSH 用户名不能为空");
            if (_credentials.Port <= 0 || _credentials.Port > 65535) throw new InvalidOperationException("SSH 端口无效");

            ConnectionInfo info;
            if (string.Equals(_credentials.AuthType, "key", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(_credentials.KeyPath) || !File.Exists(_credentials.KeyPath))
                    throw new FileNotFoundException("找不到私钥文件", _credentials.KeyPath);
                PrivateKeyFile key = string.IsNullOrEmpty(_credentials.KeyPassphrase)
                    ? new PrivateKeyFile(_credentials.KeyPath)
                    : new PrivateKeyFile(_credentials.KeyPath, _credentials.KeyPassphrase);
                info = new PrivateKeyConnectionInfo(_credentials.Host, _credentials.Port, _credentials.User, key);
            }
            else
            {
                if (string.IsNullOrEmpty(_credentials.Password))
                    throw new InvalidOperationException("SSH 密码不能为空");
                info = new PasswordConnectionInfo(_credentials.Host, _credentials.Port, _credentials.User, _credentials.Password);
            }
            info.Timeout = TimeSpan.FromSeconds(18);
            return info;
        }

        public void Connect()
        {
            Disconnect();
            ConnectionInfo info = BuildConnectionInfo();
            _client = new SshClient(info);
            _client.KeepAliveInterval = TimeSpan.FromSeconds(20);
            _client.HostKeyReceived += delegate(object sender, HostKeyEventArgs e)
            {
                _fingerprint = FormatFingerprint(e.FingerPrint);
                // 首次连接接受主机密钥；指纹会显示在界面上，供用户核对。
                e.CanTrust = true;
            };
            _client.Connect();
        }

        public void Disconnect()
        {
            if (_sftp != null)
            {
                try { _sftp.Dispose(); } catch { }
                _sftp = null;
            }
            if (_client != null)
            {
                try { if (_client.IsConnected) _client.Disconnect(); } catch { }
                try { _client.Dispose(); } catch { }
                _client = null;
            }
        }

        public CommandResult Run(string command)
        {
            return Run(command, 120000);
        }

        public CommandResult Run(string command, int timeoutMs)
        {
            CommandResult result = new CommandResult();
            if (_client == null || !_client.IsConnected)
            {
                result.Error = "SSH 尚未连接";
                return result;
            }
            try
            {
                using (SshCommand cmd = _client.CreateCommand(command))
                {
                    cmd.CommandTimeout = TimeSpan.FromMilliseconds(timeoutMs);
                    result.Output = cmd.Execute() ?? "";
                    result.Error = cmd.Error ?? "";
                    result.ExitCode = cmd.ExitStatus;
                }
            }
            catch (Exception ex)
            {
                result.Error = ex.Message;
                result.ExitCode = -1;
            }
            return result;
        }

        public CommandResult RunChecked(string command)
        {
            CommandResult r = Run(command);
            if (!r.Success)
            {
                throw new InvalidOperationException("远程命令失败：" + FirstNonEmpty(r.Error, r.Output));
            }
            return r;
        }

        public RemoteInfo Detect()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("export LANG=C LC_ALL=C;\n");
            sb.Append("echo '__OS_RELEASE_BEGIN__'; cat /etc/os-release 2>/dev/null || true; echo '__OS_RELEASE_END__';\n");
            sb.Append("echo '__REDHAT_RELEASE__'; cat /etc/redhat-release 2>/dev/null || true; echo '__REDHAT_RELEASE_END__';\n");
            sb.Append("echo '__ARCH__'; uname -m 2>/dev/null || true; echo '__KERNEL__'; uname -r 2>/dev/null || true;\n");
            sb.Append("echo '__SYSTEMD__'; command -v systemctl 2>/dev/null || true;\n");
            sb.Append("echo '__UID__'; id -u 2>/dev/null || true;\n");
            sb.Append("echo '__FRPS__'; command -v frps 2>/dev/null || true;\n");
            sb.Append("echo '__SERVICE__'; systemctl is-active frps 2>/dev/null || true;\n");
            sb.Append("echo '__END__';\n");
            CommandResult r = Run(sb.ToString(), 30000);
            if (!r.Success)
                throw new InvalidOperationException("无法识别远程系统：" + FirstNonEmpty(r.Error, r.Output));

            RemoteInfo info = new RemoteInfo();
            info.RawOsRelease = Between(r.Output, "__OS_RELEASE_BEGIN__", "__OS_RELEASE_END__").Trim();
            string redhat = Between(r.Output, "__REDHAT_RELEASE__", "__REDHAT_RELEASE_END__").Trim();
            info.ArchRaw = Between(r.Output, "__ARCH__", "__KERNEL__").Trim();
            info.Kernel = Between(r.Output, "__KERNEL__", "__SYSTEMD__").Trim();
            info.HasSystemd = Between(r.Output, "__SYSTEMD__", "__UID__").Trim().Length > 0;
            info.IsRoot = Between(r.Output, "__UID__", "__FRPS__").Trim() == "0";
            info.ExistingFrps = Between(r.Output, "__FRPS__", "__SERVICE__").Trim().Length > 0;
            string svc = Between(r.Output, "__SERVICE__", "__END__").Trim();
            info.ExistingService = svc == "active" || svc == "activating";
            info.Fingerprint = _fingerprint;

            Dictionary<string, string> kv = ParseOsRelease(info.RawOsRelease);
            if (kv.ContainsKey("ID")) info.OsId = kv["ID"].Trim().ToLowerInvariant();
            if (kv.ContainsKey("NAME")) info.OsName = kv["NAME"];
            else info.OsName = redhat;
            if (kv.ContainsKey("VERSION_ID")) info.OsVersion = kv["VERSION_ID"];
            else if (!string.IsNullOrEmpty(redhat)) info.OsVersion = redhat;
            if (string.IsNullOrEmpty(info.OsId) && !string.IsNullOrEmpty(redhat))
            {
                string lower = redhat.ToLowerInvariant();
                if (lower.Contains("centos")) info.OsId = "centos";
                else if (lower.Contains("rocky")) info.OsId = "rocky";
                else if (lower.Contains("alma")) info.OsId = "almalinux";
                else if (lower.Contains("alibaba")) info.OsId = "alinux";
                else if (lower.Contains("red hat")) info.OsId = "rhel";
                else if (lower.Contains("fedora")) info.OsId = "fedora";
            }
            info.Arch = MapArch(info.ArchRaw);
            return info;
        }

        public void Upload(string localPath, string remotePath, Action<long, long> progress)
        {
            EnsureSftp();
            using (FileStream fs = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                UploadStream(fs, remotePath, progress);
            }
        }

        public void UploadText(string text, string remotePath)
        {
            EnsureSftp();
            byte[] data = new UTF8Encoding(false).GetBytes(text);
            using (MemoryStream ms = new MemoryStream(data))
            {
                UploadStream(ms, remotePath, null);
            }
        }

        private void UploadStream(Stream source, string remotePath, Action<long, long> progress)
        {
            EnsureSftp();
            using (SftpFileStream target = _sftp.Create(remotePath))
            {
                byte[] buffer = new byte[64 * 1024];
                long total = 0;
                int read;
                while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
                {
                    target.Write(buffer, 0, read);
                    total += read;
                    if (progress != null) progress(total, source.Length);
                }
            }
        }

        private void EnsureSftp()
        {
            if (_sftp != null && _sftp.IsConnected) return;
            if (_sftp != null) { try { _sftp.Dispose(); } catch { } _sftp = null; }
            ConnectionInfo info = BuildConnectionInfo();
            _sftp = new SftpClient(info);
            _sftp.Connect();
        }

        public bool TestTcpPort(string host, int port, int timeoutMs)
        {
            try
            {
                using (TcpClient client = new TcpClient())
                {
                    IAsyncResult ar = client.BeginConnect(host, port, null, null);
                    bool ok = ar.AsyncWaitHandle.WaitOne(timeoutMs);
                    if (!ok) return false;
                    client.EndConnect(ar);
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public string GetServiceStatus()
        {
            CommandResult r = Run("systemctl is-active frps 2>/dev/null; systemctl status frps --no-pager -n 8 2>/dev/null || true", 20000);
            return (r.Output ?? "").Trim();
        }

        public string GetServiceLogs(int lines)
        {
            CommandResult r = Run("journalctl -u frps -n " + lines.ToString(CultureInfo.InvariantCulture) + " --no-pager 2>/dev/null || true", 20000);
            return (r.Output ?? "").Trim();
        }

        public void Dispose()
        {
            Disconnect();
        }

        public static string MapArch(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string a = raw.Trim().ToLowerInvariant();
            if (a == "x86_64" || a == "amd64") return "amd64";
            if (a == "aarch64" || a == "arm64") return "arm64";
            if (a.StartsWith("armv7") || a.StartsWith("armv6") || a == "arm") return "arm";
            if (a == "i386" || a == "i486" || a == "i586" || a == "i686") return "386";
            return "";
        }

        public static string FormatFingerprint(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                if (i > 0) sb.Append(":");
                sb.Append(bytes[i].ToString("X2", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static string FirstNonEmpty(string a, string b)
        {
            return string.IsNullOrEmpty(a) ? (b ?? "") : a;
        }

        private static string Between(string text, string start, string end)
        {
            if (text == null) return "";
            int i = text.IndexOf(start, StringComparison.Ordinal);
            if (i < 0) return "";
            i += start.Length;
            int j = text.IndexOf(end, i, StringComparison.Ordinal);
            if (j < 0) j = text.Length;
            return text.Substring(i, j - i);
        }

        private static Dictionary<string, string> ParseOsRelease(string text)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(text)) return d;
            string[] lines = text.Replace("\r", "").Split('\n');
            foreach (string line in lines)
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1).Trim();
                if (val.Length >= 2 && ((val[0] == '"' && val[val.Length - 1] == '"')
                    || (val[0] == '\'' && val[val.Length - 1] == '\'')))
                {
                    val = val.Substring(1, val.Length - 2);
                }
                d[key] = val;
            }
            return d;
        }
    }
}
