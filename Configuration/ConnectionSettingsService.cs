using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace Nastiks.Configuration
{
    public sealed class ConnectionSettingsService
    {
        private readonly string _settingsDirectory;
        private readonly string _settingsPath;

        public ConnectionSettingsService()
        {
            _settingsDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Nastiks");
            _settingsPath = Path.Combine(_settingsDirectory, "connection.settings.xml");
        }

        public string SettingsPath
        {
            get { return _settingsPath; }
        }

        public bool Exists()
        {
            return File.Exists(_settingsPath);
        }

        public ConnectionSettings Load()
        {
            if (!File.Exists(_settingsPath))
            {
                return null;
            }

            var document = XDocument.Load(_settingsPath);
            var root = document.Root;
            if (root == null)
            {
                return null;
            }

            return new ConnectionSettings
            {
                ServerName = (string)root.Element("ServerName"),
                DatabaseName = (string)root.Element("DatabaseName"),
                AuthenticationMode = (string)root.Element("AuthenticationMode"),
                UserName = (string)root.Element("UserName"),
                Password = Decrypt((string)root.Element("Password"))
            };
        }

        public void Save(ConnectionSettings settings)
        {
            Directory.CreateDirectory(_settingsDirectory);

            var document = new XDocument(
                new XElement("ConnectionSettings",
                    new XElement("ServerName", settings.ServerName ?? string.Empty),
                    new XElement("DatabaseName", settings.DatabaseName ?? string.Empty),
                    new XElement("AuthenticationMode", settings.AuthenticationMode ?? string.Empty),
                    new XElement("UserName", settings.UserName ?? string.Empty),
                    new XElement("Password", Encrypt(settings.Password))));

            document.Save(_settingsPath);
        }

        public void Clear()
        {
            if (File.Exists(_settingsPath))
            {
                File.Delete(_settingsPath);
            }
        }

        private static string Encrypt(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var bytes = Encoding.UTF8.GetBytes(value);
            var encrypted = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(encrypted);
        }

        private static string Decrypt(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            try
            {
                var encrypted = Convert.FromBase64String(value);
                var bytes = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                return string.Empty;
            }
        }
    }
}
