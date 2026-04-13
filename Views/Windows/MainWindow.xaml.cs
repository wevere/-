using System.Windows;
using Nastiks.ViewModels;

namespace Nastiks.Views.Windows
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;

        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = viewModel;

            _viewModel.LogoutRequested += OnLogoutRequested;
            _viewModel.RequestsPage.RequestCardRequested += OnRequestCardRequested;
            _viewModel.AdministrationPage.OpenConnectionSettingsRequested += OnOpenConnectionSettingsRequested;
        }

        private void OnOpenConnectionSettingsRequested()
        {
            var setupWindow = new ConnectionSetupWindow(new ConnectionSetupViewModel(((App)Application.Current).Services, false));
            setupWindow.Owner = this;
            var result = setupWindow.ShowDialog();
            if (result == true)
            {
                ((App)Application.Current).Services.ReloadDatabaseServices();
                ((App)Application.Current).RestartToLogin(this);
            }
        }

        private void OnLogoutRequested()
        {
            ((App)Application.Current).RestartToLogin(this);
        }

        private void OnRequestCardRequested(int? requestId)
        {
            var requestWindow = new RequestCardWindow(new RequestCardViewModel(((App)Application.Current).Services, _viewModel.CurrentUser, requestId));
            requestWindow.Owner = this;
            requestWindow.ShowDialog();
            _viewModel.RequestsPage.RefreshData();
            _viewModel.WorkLogsPage.RefreshData();
            _viewModel.DashboardPage.RefreshData();
        }
    }
}
