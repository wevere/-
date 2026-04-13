using System;
using Nastiks.Helpers;
using Nastiks.Models;
using Nastiks.Services;

namespace Nastiks.ViewModels
{
    public sealed class MainViewModel : ViewModelBase
    {
        private object _currentPage;

        public MainViewModel(ApplicationContext services, UserModel currentUser)
        {
            CurrentUser = currentUser;

            DashboardPage = new DashboardViewModel(services, currentUser);
            UsersPage = new UsersViewModel(services, currentUser);
            ConsumersPage = new ConsumersViewModel(services, currentUser);
            EnergyObjectsPage = new EnergyObjectsViewModel(services, currentUser);
            RequestsPage = new RequestsViewModel(services, currentUser);
            WorkLogsPage = new WorkLogsViewModel(services, currentUser);
            ReportsPage = new ReportsViewModel(services, currentUser);
            AdministrationPage = new AdministrationViewModel(services, currentUser);

            NavigateCommand = new RelayCommand(parameter => Navigate(parameter == null ? string.Empty : parameter.ToString()));
            LogoutCommand = new RelayCommand(() => LogoutRequested?.Invoke());

            Navigate("Dashboard");
        }

        public event Action LogoutRequested;

        public UserModel CurrentUser { get; private set; }

        public DashboardViewModel DashboardPage { get; private set; }
        public UsersViewModel UsersPage { get; private set; }
        public ConsumersViewModel ConsumersPage { get; private set; }
        public EnergyObjectsViewModel EnergyObjectsPage { get; private set; }
        public RequestsViewModel RequestsPage { get; private set; }
        public WorkLogsViewModel WorkLogsPage { get; private set; }
        public ReportsViewModel ReportsPage { get; private set; }
        public AdministrationViewModel AdministrationPage { get; private set; }

        public RelayCommand NavigateCommand { get; private set; }
        public RelayCommand LogoutCommand { get; private set; }

        public object CurrentPage
        {
            get { return _currentPage; }
            set { SetProperty(ref _currentPage, value); }
        }

        public string UserCaption
        {
            get { return CurrentUser.FullName + " (" + CurrentUser.Role + ")"; }
        }

        public bool CanManageUsers
        {
            get { return CurrentUser.Role == Catalogs.RoleAdministrator; }
        }

        public bool CanManageConsumers
        {
            get { return CurrentUser.Role == Catalogs.RoleAdministrator || CurrentUser.Role == Catalogs.RoleDispatcher; }
        }

        public bool CanManageEnergyObjects
        {
            get { return CurrentUser.Role == Catalogs.RoleAdministrator || CurrentUser.Role == Catalogs.RoleDispatcher; }
        }

        public bool CanManageRequests
        {
            get { return true; }
        }

        public bool CanViewReports
        {
            get { return CurrentUser.Role == Catalogs.RoleAdministrator || CurrentUser.Role == Catalogs.RoleDispatcher; }
        }

        public bool CanManageAdministration
        {
            get { return CurrentUser.Role == Catalogs.RoleAdministrator; }
        }

        private void Navigate(string pageKey)
        {
            switch (pageKey)
            {
                case "Users":
                    CurrentPage = UsersPage;
                    UsersPage.RefreshData();
                    break;
                case "Consumers":
                    CurrentPage = ConsumersPage;
                    ConsumersPage.RefreshData();
                    break;
                case "EnergyObjects":
                    CurrentPage = EnergyObjectsPage;
                    EnergyObjectsPage.RefreshData();
                    break;
                case "Requests":
                    CurrentPage = RequestsPage;
                    RequestsPage.RefreshData();
                    break;
                case "WorkLogs":
                    CurrentPage = WorkLogsPage;
                    WorkLogsPage.RefreshData();
                    break;
                case "Reports":
                    CurrentPage = ReportsPage;
                    ReportsPage.RefreshData();
                    break;
                case "Administration":
                    CurrentPage = AdministrationPage;
                    AdministrationPage.RefreshData();
                    break;
                default:
                    CurrentPage = DashboardPage;
                    DashboardPage.RefreshData();
                    break;
            }
        }
    }
}
