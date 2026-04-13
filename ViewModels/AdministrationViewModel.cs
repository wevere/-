using System;
using Nastiks.Helpers;
using Nastiks.Models;
using Nastiks.Services;

namespace Nastiks.ViewModels
{
    public sealed class AdministrationViewModel : ViewModelBase, IPageViewModel
    {
        private readonly ApplicationContext _services;
        private readonly UserModel _currentUser;
        private string _serverName;
        private string _databaseName;
        private string _authenticationMode;
        private string _lastBackupPath;
        private string _statusMessage;

        public AdministrationViewModel(ApplicationContext services, UserModel currentUser)
        {
            _services = services;
            _currentUser = currentUser;

            OpenConnectionSettingsCommand = new RelayCommand(OpenConnectionSettings);
            CreateBackupCommand = new RelayCommand(CreateBackup);

            RefreshData();
        }

        public event Action OpenConnectionSettingsRequested;

        public string PageTitle
        {
            get { return "Администрирование"; }
        }

        public RelayCommand OpenConnectionSettingsCommand { get; private set; }
        public RelayCommand CreateBackupCommand { get; private set; }

        public string ServerName
        {
            get { return _serverName; }
            set { SetProperty(ref _serverName, value); }
        }

        public string DatabaseName
        {
            get { return _databaseName; }
            set { SetProperty(ref _databaseName, value); }
        }

        public string AuthenticationMode
        {
            get { return _authenticationMode; }
            set { SetProperty(ref _authenticationMode, value); }
        }

        public string LastBackupPath
        {
            get { return _lastBackupPath; }
            set { SetProperty(ref _lastBackupPath, value); }
        }

        public string StatusMessage
        {
            get { return _statusMessage; }
            set { SetProperty(ref _statusMessage, value); }
        }

        public void RefreshData()
        {
            var settings = _services.ConnectionSettingsService.Load();
            ServerName = settings != null ? settings.ServerName : "Не настроено";
            DatabaseName = settings != null ? settings.DatabaseName : "Не настроено";
            AuthenticationMode = settings != null ? settings.AuthenticationMode : "Не настроено";
        }

        private void OpenConnectionSettings()
        {
            if (_currentUser.Role != Catalogs.RoleAdministrator)
            {
                _services.DialogService.ShowWarning("Настройка подключения доступна только администратору.");
                return;
            }

            OpenConnectionSettingsRequested?.Invoke();
        }

        private void CreateBackup()
        {
            if (_currentUser.Role != Catalogs.RoleAdministrator)
            {
                _services.DialogService.ShowWarning("Создание резервной копии доступно только администратору.");
                return;
            }

            var defaultName = (string.IsNullOrWhiteSpace(DatabaseName) ? "NastiksDb" : DatabaseName)
                              + "_backup_"
                              + DateTime.Now.ToString("yyyyMMdd_HHmm")
                              + ".bak";

            var backupPath = _services.FileDialogService.SaveBackup(defaultName);
            if (string.IsNullOrWhiteSpace(backupPath))
            {
                return;
            }

            try
            {
                var databaseName = _services.BackupService.CreateBackup(backupPath);
                LastBackupPath = backupPath;
                StatusMessage = "Резервная копия базы \"" + databaseName + "\" успешно создана.";
                _services.DialogService.ShowInfo(StatusMessage);
            }
            catch (Exception ex)
            {
                StatusMessage = "Не удалось создать резервную копию.";
                _services.DialogService.ShowError(
                    StatusMessage + "\n\nПроверьте путь для сохранения и права службы SQL Server на запись в выбранную папку.\n\n" + ex.Message);
            }
        }
    }
}
