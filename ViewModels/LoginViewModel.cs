using System;
using Nastiks.Helpers;
using Nastiks.Models;
using Nastiks.Services;

namespace Nastiks.ViewModels
{
    public sealed class LoginViewModel : ViewModelBase
    {
        private readonly ApplicationContext _services;
        private string _login;
        private string _password;
        private string _statusMessage;

        public LoginViewModel(ApplicationContext services)
        {
            _services = services;
            LoginCommand = new RelayCommand(ExecuteLogin);
            OpenRegistrationCommand = new RelayCommand(() => OpenRegistrationRequested?.Invoke());
        }

        public event Action<UserModel> LoginSucceeded;
        public event Action OpenRegistrationRequested;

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

        public string StatusMessage
        {
            get { return _statusMessage; }
            set { SetProperty(ref _statusMessage, value); }
        }

        public RelayCommand LoginCommand { get; private set; }
        public RelayCommand OpenRegistrationCommand { get; private set; }

        private void ExecuteLogin()
        {
            if (string.IsNullOrWhiteSpace(Login) || string.IsNullOrWhiteSpace(Password))
            {
                StatusMessage = "Введите логин и пароль.";
                return;
            }

            try
            {
                var user = _services.AuthService.Authenticate(Login.Trim(), Password);
                if (user == null)
                {
                    StatusMessage = "Неверный логин или пароль.";
                    return;
                }

                if (!user.IsActive)
                {
                    StatusMessage = "Учетная запись заблокирована администратором.";
                    return;
                }

                StatusMessage = string.Empty;
                LoginSucceeded?.Invoke(user);
            }
            catch (Exception ex)
            {
                StatusMessage = "Ошибка авторизации: " + ex.Message;
            }
        }
    }
}
