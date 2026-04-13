using System;
using System.Data.SqlClient;
using Nastiks.Configuration;
using Nastiks.Data;

namespace Nastiks.Services
{
    public sealed class BackupService
    {
        private readonly SqlConnectionFactory _connectionFactory;
        private readonly ConnectionSettingsService _connectionSettingsService;

        public BackupService(SqlConnectionFactory connectionFactory, ConnectionSettingsService connectionSettingsService)
        {
            _connectionFactory = connectionFactory;
            _connectionSettingsService = connectionSettingsService;
        }

        public string CreateBackup(string backupFilePath)
        {
            if (string.IsNullOrWhiteSpace(backupFilePath))
            {
                throw new ArgumentException("Не указан путь для резервной копии.", "backupFilePath");
            }

            var settings = _connectionSettingsService.Load();
            if (settings == null || string.IsNullOrWhiteSpace(settings.DatabaseName))
            {
                throw new InvalidOperationException("Подключение к базе данных не настроено.");
            }

            using (var connection = _connectionFactory.CreateMasterConnection(settings))
            {
                connection.Open();
                using (var command = new SqlCommand(
                    "BACKUP DATABASE [" + EscapeDatabaseName(settings.DatabaseName) + "] TO DISK = @backupPath WITH INIT, COPY_ONLY",
                    connection))
                {
                    command.CommandTimeout = 0;
                    command.Parameters.AddWithValue("@backupPath", backupFilePath);
                    command.ExecuteNonQuery();
                }
            }

            return settings.DatabaseName;
        }

        private static string EscapeDatabaseName(string databaseName)
        {
            return databaseName.Replace("]", "]]");
        }
    }
}
