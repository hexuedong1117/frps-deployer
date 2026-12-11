using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace FrpsDeployer
{
    public static class Storage
    {
        public static string DataDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FrpsDeployer");
            }
        }

        public static string CacheDir
        {
            get { return Path.Combine(DataDir, "cache"); }
        }

        public static string SettingsPath
        {
            get { return Path.Combine(DataDir, "servers.json"); }
        }

        public static AppSettings Load()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                if (!File.Exists(SettingsPath)) return new AppSettings();
                string json = File.ReadAllText(SettingsPath, Encoding.UTF8);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                AppSettings s = ser.Deserialize<AppSettings>(json);
                if (s == null) return new AppSettings();
                if (s.Servers == null) s.Servers = new List<ServerProfile>();
                foreach (ServerProfile p in s.Servers)
                {
                    if (string.IsNullOrEmpty(p.Id)) p.Id = Guid.NewGuid().ToString("N");
                    if (p.SshPort <= 0) p.SshPort = 22;
                    if (string.IsNullOrEmpty(p.User)) p.User = "root";
                    if (string.IsNullOrEmpty(p.AuthType)) p.AuthType = "password";
                }
                return s;
            }
            catch
            {
                return new AppSettings();
            }
        }

        public static void Save(AppSettings settings)
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                string json = ser.Serialize(settings);
                string tmp = SettingsPath + ".tmp";
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                if (File.Exists(SettingsPath)) File.Delete(SettingsPath);
                File.Move(tmp, SettingsPath);
            }
            catch
            {
            }
        }

        public static string Protect(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            try
            {
                byte[] data = Encoding.UTF8.GetBytes(value);
                byte[] enc = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
                return Convert.ToBase64String(enc);
            }
            catch
            {
                return "";
            }
        }

        public static string Unprotect(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            try
            {
                byte[] enc = Convert.FromBase64String(value);
                byte[] data = ProtectedData.Unprotect(enc, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(data);
            }
            catch
            {
                return "";
            }
        }

        public static string NewId()
        {
            return Guid.NewGuid().ToString("N");
        }
    }
}
