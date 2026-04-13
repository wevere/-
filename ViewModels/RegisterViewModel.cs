using System;
using System.Collections.ObjectModel;
using Nastiks.Helpers;
using Nastiks.Models;
using Nastiks.Services;

namespace Nastiks.ViewModels
{
    public sealed class RegisterViewModel : ViewModelBase
    {
        private readonly ApplicationContext _services;
        private string _fullName;
        private string _login;
        private string _password;
        private string _confirmPassword;
        private string _selectedRole;
        private string _phone;
        private string _statusMessage;

        public RegisterViewModel(ApplicationContext services)
        {
            _services = services;
            Roles = new ObservableCollection<string>(Catalogs.PublicRegistrationRoles);
            SelectedRole = Roles.Count > 0 ? Roles[0] : string.Empty;

            RegisterCommand = new RelayCommand(RegisterUser);
            CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(false));
        }

        public event Action<bool> CloseRequested;

        public ObservableCollection<string> Roles { get; private set; }

        public string FullName
        {
            get { return _fullName; }
            set { SetProperty(ref _fullName, value); }
        }

        public string Login
        {
            get { return _login; }
            set { SetProperty(ref _login, value); }
        }

        public string Password
        {
            get { return _password; }
            set { SetProperty(ref _password, value); }
        }

        public string ConfirmPassword
        {
            get { return _confirmPassword; }
            set { SetProperty(ref _confirmPassword, value); }
        }

        public string SelectedRole
        {
            get { return _selectedRole; }
            set { SetProperty(ref _selectedRole, value); }
        }

        public string Phone
        {
            get { return _phone; }
            set { SetProperty(ref _phone, value); }
        }

        public string StatusMessage
        {
            get { return _statusMessage; }
            set { SetProperty(ref _statusMessage, value); }
        }

        public RelayCommand RegisterCommand { get; private set; }
        public RelayCommand CancelCommand { get; private set; }

        private void RegisterUser()
        {
            if (string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(Password))
            {
                StatusMessage = "Заполните обязательные поля.";
                return;
            }

            if (Password != ConfirmPassword)
            {
                StatusMessage = "Пароли не совпадают.";
                return;
            }

            if (_services.UserService.LoginExists(Login.Trim()))
            {
                StatusMessage = "Пользователь с таким логином уже существует.";
                return;
            }

            try
            {
                _services.UserService.RegisterUser(
                    new UserModel
                    {
                        FullName = FullName.Trim(),
                        Login = Login.Trim(),
                        Role = SelectedRole,
                        Phone = Phone,
                        IsActive = true
                    },
                    Password);

                StatusMessage = "Регистрация выполнена успешно.";
                CloseRequested?.Invoke(true);
            }
            catch (Exception ex)
            {
                StatusMessage = "Не удалось зарегистрировать пользователя: " + ex.Message;
            }
        }
    }
}
