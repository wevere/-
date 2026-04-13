using System.Data.SqlClient;
using Nastiks.Helpers;

namespace Nastiks.Configuration
{
    public sealed class ConnectionSettings
    {
        public string ServerName { get; set; }
        public string DatabaseName { get; set; }
        public string AuthenticationMode { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }

        public bool UseWindowsAuthentication
        {
            get { return AuthenticationMode == Catalogs.AuthModeWindows; }
        }

        public SqlConnectionStringBuilder ToBuilder(string databaseOverride = null)
        {
            var builder = new SqlConnectionStringBuilder
            {
                DataSource = ServerName,
                InitialCatalog = string.IsNullOrWhiteSpace(databaseOverride) ? DatabaseName : databaseOverride,
                IntegratedSecurity = UseWindowsAuthentication,
                ConnectTimeout = 5,
                MultipleActiveResultSets = false,
                TrustServerCertificate = true
            };

            if (!UseWindowsAuthentication)
            {
                builder.UserID = UserName;
                builder.Password = Password;
            }

            return builder;
        }

        public string BuildConnectionString()
        {
            return ToBuilder().ConnectionString;
        }
    }
}
