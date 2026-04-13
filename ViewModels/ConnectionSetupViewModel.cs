using System;
using System.Collections.Generic;
using Nastiks.Configuration;
using Nastiks.Helpers;
using Nastiks.Services;

namespace Nastiks.ViewModels
{
    public sealed class ConnectionSetupViewModel : ViewModelBase
    {
        private readonly ApplicationContext _services;
        private string _existingServerName;
        private string _existingDatabaseName;
        private string _existingAuthenticationMode;
        private string _existingUserName;
        private string _existingPassword;
        private string _existingStatusMessage;
        private string _newServerName;
        private string _newDatabaseName;
        private string _newAuthenticationMode;
        private string _newUserName;
        private string _newPassword;
        private string _createStatusMessage;

        public ConnectionSetupViewModel(ApplicationContext services, bool isInitialSetup)
        {
            _services = services;
            IsInitialSetup = isInitialSetup;
            AuthenticationModes = Catalogs.AuthenticationModes;
            DemoAccounts = new[]
            {
                "admin / demo123 — администратор",
                "dispatcher / demo123 — диспетчер",
                "technician1 / demo123 — исполнитель",
                "technician2 / demo123 — исполнитель"
            };

            ExistingAuthenticationMode = Catalogs.AuthModeWindows;
            NewAuthenticationMode = Catalogs.AuthModeWindows;
            ExistingServerName = @".\SQLEXPRESS";
            NewServerName = @".\SQLEXPRESS";

            var currentSettings = _services.ConnectionSettingsService.Load();
            if (currentSettings != null)
            {
                ExistingServerName = currentSettings.ServerName;
                ExistingDatabaseName = currentSettings.DatabaseName;
                ExistingAuthenticationMode = currentSettings.AuthenticationMode;
                ExistingUserName = currentSettings.UserName;
                ExistingPassword = currentSettings.Password;

                NewServerName = currentSettings.ServerName;
                NewAuthenticationMode = currentSettings.AuthenticationMode;
                NewUserName = currentSettings.UserName;
                NewPassword = currentSettings.Password;
            }

            TestConnectionCommand = new RelayCommand(TestConnection);
            SaveExistingConnectionCommand = new RelayCommand(SaveExistingConnection);
            CreateDatabaseCommand = new RelayCommand(CreateDatabase);
            CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(false));
        }

        public event Action<bool> CloseRequested;

        public bool IsInitialSetup { get; private set; }
        public IReadOnlyList<string> AuthenticationModes { get; private set; }
        public IReadOnlyList<string> DemoAccounts { get; private set; }

        public string ExistingServerName
        {
            get { return _existingServerName; }
            set { SetProperty(ref _existingServerName, value); }
        }

        public string ExistingDatabaseName
        {
            get { return _existingDatabaseName; }
            set { SetProperty(ref _existingDatabaseName, value); }
        }

        public string ExistingAuthenticationMode
        {
            get { return _existingAuthenticationMode; }
            set { SetProperty(ref _existingAuthenticationMode, value); }
        }

        public string ExistingUserName
        {
            get { return _existingUserName; }
            set { SetProperty(ref _existingUserName, value); }
        }

        public string ExistingPassword
        {
            get { return _existingPassword; }
            set { SetProperty(ref _existingPassword, value); }
        }

        public string ExistingStatusMessage
        {
            get { return _existingStatusMessage; }
            set { SetProperty(ref _existingStatusMessage, value); }
        }

        public string NewServerName
        {
            get { return _newServerName; }
            set { SetProperty(ref _newServerName, value); }
        }

        public string NewDatabaseName
        {
            get { return _newDatabaseName; }
            set { SetProperty(ref _newDatabaseName, value); }
        }

        public string NewAuthenticationMode
        {
            get { return _newAuthenticationMode; }
            set { SetProperty(ref _newAuthenticationMode, value); }
        }

        public string NewUserName
        {
            get { return _newUserName; }
            set { SetProperty(ref _newUserName, value); }
        }

        public string NewPassword
        {
            get { return _newPassword; }
            set { SetProperty(ref _newPassword, value); }
        }

        public string CreateStatusMessage
        {
            get { return _createStatusMessage; }
            set { SetProperty(ref _createStatusMessage, value); }
        }

        public RelayCommand TestConnectionCommand { get; private set; }
        public RelayCommand SaveExistingConnectionCommand { get; private set; }
        public RelayCommand CreateDatabaseCommand { get; private set; }
        public RelayCommand CancelCommand { get; private set; }

        private void TestConnection()
        {
            var settings = BuildExistingSettings();
            if (settings == null)
            {
                return;
            }

            var result = _services.ConnectionSetupService.ProbeDatabaseConnection(settings);
            ExistingStatusMessage = result.IsSuccess
                ? "Проверка успешна. " + result.Message
                : FormatProbeMessage(result);
        }

        private void SaveExistingConnection()
        {
            var settings = BuildExistingSettings();
            if (settings == null)
            {
                return;
            }

            var result = _services.ConnectionSetupService.ProbeDatabaseConnection(settings);
            ExistingStatusMessage = result.IsSuccess ? result.Message : FormatProbeMessage(result);
            if (!result.IsSuccess)
            {
                return;
            }

            _services.ConnectionSetupService.SaveSettings(settings);
            ExistingStatusMessage = "Настройки подключения сохранены.";
            CloseRequested?.Invoke(true);
        }

        private void CreateDatabase()
        {
            var settings = BuildNewSettings();
            if (settings == null)
            {
                return;
            }

            var result = _services.ConnectionSetupService.CreateDatabase(settings);
            CreateStatusMessage = result.IsSuccess ? result.Message : FormatProbeMessage(result);
            if (!result.IsSuccess)
            {
                return;
            }

            _services.DialogService.ShowInfo(result.Message, "База данных создана");
            _services.ConnectionSetupService.SaveSettings(settings);
            CloseRequested?.Invoke(true);
        }

        private ConnectionSettings BuildExistingSettings()
        {
            if (string.IsNullOrWhiteSpace(ExistingServerName) || string.IsNullOrWhiteSpace(ExistingDatabaseName))
            {
                ExistingStatusMessage = "Укажите сервер и имя базы данных.";
                return null;
            }

            if (ExistingAuthenticationMode == Catalogs.AuthModeSqlServer
                && (string.IsNullOrWhiteSpace(ExistingUserName) || string.IsNullOrWhiteSpace(ExistingPassword)))
            {
                ExistingStatusMessage = "Для SQL Server Authentication укажите логин и пароль.";
                return null;
            }

            return new ConnectionSettings
            {
                ServerName = ExistingServerName.Trim(),
                DatabaseName = ExistingDatabaseName.Trim(),
                AuthenticationMode = ExistingAuthenticationMode,
                UserName = ExistingUserName,
                Password = ExistingPassword
            };
        }

        private ConnectionSettings BuildNewSettings()
        {
            if (string.IsNullOrWhiteSpace(NewServerName) || string.IsNullOrWhiteSpace(NewDatabaseName))
            {
                CreateStatusMessage = "Укажите сервер и имя новой базы данных.";
                return null;
            }

            if (NewAuthenticationMode == Catalogs.AuthModeSqlServer
                && (string.IsNullOrWhiteSpace(NewUserName) || string.IsNullOrWhiteSpace(NewPassword)))
            {
                CreateStatusMessage = "Для SQL Server Authentication укажите логин и пароль.";
                return null;
            }

            return new ConnectionSettings
            {
                ServerName = NewServerName.Trim(),
                DatabaseName = NewDatabaseName.Trim(),
                AuthenticationMode = NewAuthenticationMode,
                UserName = NewUserName,
                Password = NewPassword
            };
        }

        private static string FormatProbeMessage(ConnectionProbeResult result)
        {
            if (result == null)
            {
                return "Неизвестная ошибка.";
            }

            if (string.IsNullOrWhiteSpace(result.TechnicalMessage))
            {
                return result.Message;
            }

            return result.Message + Environment.NewLine + "Техническая причина: " + result.TechnicalMessage;
        }
    }
}
