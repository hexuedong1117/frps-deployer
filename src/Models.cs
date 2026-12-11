using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace FrpsDeployer
{
    public class ServerProfile
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Host { get; set; }
        public int SshPort { get; set; }
        public string User { get; set; }
        public string AuthType { get; set; }
        public string PasswordProtected { get; set; }
        public string KeyPath { get; set; }
        public string KeyPassphraseProtected { get; set; }
        public string LastOs { get; set; }
        public string LastArch { get; set; }
        public string LastFingerprint { get; set; }

        public ServerProfile()
        {
            Id = Guid.NewGuid().ToString("N");
            Name = "新服务器";
            Host = "";
            SshPort = 22;
            User = "root";
            AuthType = "password";
            PasswordProtected = "";
            KeyPath = "";
            KeyPassphraseProtected = "";
            LastOs = "";
            LastArch = "";
            LastFingerprint = "";
        }

        [ScriptIgnore]
        public string DisplayName
        {
            get { return string.IsNullOrEmpty(Name) ? Host : Name; }
        }

        [ScriptIgnore]
        public string DisplayHost
        {
            get
            {
                if (string.IsNullOrEmpty(Host)) return "尚未填写地址";
                return string.Format("{0}@{1}:{2}", string.IsNullOrEmpty(User) ? "root" : User, Host, SshPort);
            }
        }
    }

    public class AppSettings
    {
        public List<ServerProfile> Servers { get; set; }
        public string SelectedServerId { get; set; }

        public AppSettings()
        {
            Servers = new List<ServerProfile>();
            SelectedServerId = "";
        }
    }

    public class DeployOptions
    {
        public string FrpVersion { get; set; }
        public string DownloadSource { get; set; }
        public string CustomDownloadUrl { get; set; }
        public int BindPort { get; set; }
        public int DashboardPort { get; set; }
        public string DashboardUser { get; set; }
        public string DashboardPassword { get; set; }
        public string Token { get; set; }
        public string InstallPath { get; set; }
        public string ConfigPath { get; set; }
        public string ServicePath { get; set; }

        public DeployOptions()
        {
            FrpVersion = "0.61.2";
            DownloadSource = "github";
            CustomDownloadUrl = "";
            BindPort = 7000;
            DashboardPort = 7500;
            DashboardUser = "admin";
            DashboardPassword = RandomText(14);
            Token = RandomText(32);
            InstallPath = "/usr/local/bin/frps";
            ConfigPath = "/etc/frp/frps.toml";
            ServicePath = "/etc/systemd/system/frps.service";
        }

        public static string RandomText(int length)
        {
            const string chars = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            byte[] bytes = new byte[length];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            StringBuilder sb = new StringBuilder(length);
            for (int i = 0; i < length; i++)
            {
                sb.Append(chars[bytes[i] % chars.Length]);
            }
            return sb.ToString();
        }

        public string BuildDownloadUrl(string arch)
        {
            string fileName = string.Format("frp_{0}_linux_{1}.tar.gz", FrpVersion, arch);
            if (string.Equals(DownloadSource, "custom", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrEmpty(CustomDownloadUrl))
            {
                return CustomDownloadUrl.Replace("{version}", FrpVersion).Replace("{arch}", arch);
            }
            if (string.Equals(DownloadSource, "ghfast", StringComparison.OrdinalIgnoreCase))
            {
                return "https://ghfast.top/https://github.com/fatedier/frp/releases/download/v"
                    + FrpVersion + "/" + fileName;
            }
            return "https://github.com/fatedier/frp/releases/download/v"
                + FrpVersion + "/" + fileName;
        }
    }

    public class RemoteInfo
    {
        public string OsId { get; set; }
        public string OsName { get; set; }
        public string OsVersion { get; set; }
        public string ArchRaw { get; set; }
        public string Arch { get; set; }
        public string Kernel { get; set; }
        public bool HasSystemd { get; set; }
        public bool IsRoot { get; set; }
        public bool ExistingFrps { get; set; }
        public bool ExistingService { get; set; }
        public string Fingerprint { get; set; }
        public string RawOsRelease { get; set; }

        public RemoteInfo()
        {
            OsId = "";
            OsName = "";
            OsVersion = "";
            ArchRaw = "";
            Arch = "";
            Kernel = "";
            Fingerprint = "";
            RawOsRelease = "";
        }

        public string OsDisplay
        {
            get
            {
                string n = string.IsNullOrEmpty(OsName) ? OsId : OsName;
                if (!string.IsNullOrEmpty(OsVersion)) return n + " " + OsVersion;
                return n;
            }
        }

        public bool IsSupported
        {
            get
            {
                return IsSupportedOsId(OsId) && !string.IsNullOrEmpty(Arch) && HasSystemd;
            }
        }

        public static bool IsSupportedOsId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            switch (id.ToLowerInvariant())
            {
                case "ubuntu":
                case "debian":
                case "centos":
                case "rocky":
                case "almalinux":
                case "rhel":
                case "alinux":
                case "alibaba":
                case "fedora":
                    return true;
            }
            return false;
        }
    }

    public class DeploymentResult
    {
        public bool Success { get; set; }
        public bool PortReachable { get; set; }
        public string Message { get; set; }
        public string ServiceStatus { get; set; }
        public string DashboardCommand { get; set; }

        public DeploymentResult()
        {
            Message = "";
            ServiceStatus = "";
            DashboardCommand = "";
        }
    }
}
