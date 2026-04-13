using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Nastiks.Models;
using Nastiks.Services;
using Nastiks.ViewModels;
using Nastiks.Views.Windows;

namespace Nastiks
{
    public partial class App : Application
    {
        public ApplicationContext Services { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var culture = CultureInfo.GetCultureInfo("ru-RU");
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;

            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Services = new ApplicationContext();

            if (!Services.ConnectionSetupService.HasUsableConnection(out _))
            {
                var setupWindow = new ConnectionSetupWindow(new ConnectionSetupViewModel(Services, true));
                var setupResult = setupWindow.ShowDialog();
                if (setupResult != true)
                {
                    Shutdown();
                    return;
                }

                Services.ReloadDatabaseServices();
            }

            ShowLoginWindow();
        }

        public void ShowLoginWindow()
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var loginWindow = new LoginWindow(new LoginViewModel(Services));
            MainWindow = loginWindow;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            loginWindow.Show();
        }

        public void ShowMainWindow(UserModel user, Window sourceWindow)
        {
            Services.SessionService.SignIn(user);
            var mainWindow = new MainWindow(new MainViewModel(Services, user));
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            mainWindow.Show();
            sourceWindow.Close();
            MainWindow = mainWindow;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
        }

        public void RestartToLogin(Window sourceWindow)
        {
            Services.SessionService.SignOut();
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var loginWindow = new LoginWindow(new LoginViewModel(Services));
            loginWindow.Show();
            MainWindow = loginWindow;
            sourceWindow.Close();
            ShutdownMode = ShutdownMode.OnMainWindowClose;
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Services.DialogService.ShowError(
                "Произошла непредвиденная ошибка. Приложение продолжит работу, если это возможно.\n\n" + e.Exception.Message,
                "Ошибка приложения");
            e.Handled = true;
        }

        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var exception = e.ExceptionObject as Exception;
            Services.DialogService.ShowError(
                "Критическая ошибка приложения.\n\n" + (exception != null ? exception.Message : "Неизвестная ошибка."),
                "Критическая ошибка");
        }
    }
}
