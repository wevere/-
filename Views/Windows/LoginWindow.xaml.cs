using System.Windows;
using System.Windows.Input;
using Nastiks.ViewModels;

namespace Nastiks.Views.Windows
{
    public partial class LoginWindow : Window
    {
        private readonly LoginViewModel _viewModel;

        public LoginWindow(LoginViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;

            _viewModel.LoginSucceeded += OnLoginSucceeded;
            _viewModel.OpenRegistrationRequested += OnOpenRegistrationRequested;
        }

        private void OnLoginSucceeded(Models.UserModel user)
        {
            ((App)Application.Current).ShowMainWindow(user, this);
        }

        private void OnOpenRegistrationRequested()
        {
            var registerWindow = new RegisterWindow(new RegisterViewModel(((App)Application.Current).Services));
            registerWindow.Owner = this;
            registerWindow.ShowDialog();
        }

        private void OnCloseClicked(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void OnDragWindow(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }
    }
}
