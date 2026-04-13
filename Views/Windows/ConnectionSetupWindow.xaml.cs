using System.Windows;
using System.Windows.Input;
using Nastiks.ViewModels;

namespace Nastiks.Views.Windows
{
    public partial class ConnectionSetupWindow : Window
    {
        public ConnectionSetupWindow(ConnectionSetupViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
            Title = viewModel.IsInitialSetup ? "Первоначальная настройка" : "Настройки подключения";
            viewModel.CloseRequested += OnCloseRequested;
        }

        private void OnCloseRequested(bool success)
        {
            DialogResult = success;
            Close();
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
