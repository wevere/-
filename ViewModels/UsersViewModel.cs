using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Data;
using Nastiks.Helpers;
using Nastiks.Models;
using Nastiks.Services;

namespace Nastiks.ViewModels
{
    public sealed class UsersViewModel : ViewModelBase, IPageViewModel
    {
        private readonly ApplicationContext _services;
        private readonly UserModel _currentUser;
        private UserModel _selectedUser;
        private UserModel _editUser;
        private string _editPassword;
        private string _confirmPassword;
        private string _searchText;
        private string _selectedRoleFilter;
        private string _selectedActivityFilter;
        private string _selectedGroupBy;
        private string _summaryText;
        private ICollectionView _itemsView;

        public UsersViewModel(ApplicationContext services, UserModel currentUser)
        {
            _services = services;
            _currentUser = currentUser;
            Items = new ObservableCollection<UserModel>();
            Roles = new ObservableCollection<string>(Catalogs.Roles);
            RoleFilters = new ObservableCollection<string>(new[] { "Все" }.Concat(Catalogs.Roles));
            ActivityFilters = new ObservableCollection<string>(new[] { "Все", "Только активные", "Только заблокированные" });
            GroupByOptions = new ObservableCollection<string>(new[] { "Нет", "Роль", "Статус" });

            SelectedRoleFilter = RoleFilters[0];
            SelectedActivityFilter = ActivityFilters[0];
            SelectedGroupBy = GroupByOptions[0];

            RefreshCommand = new RelayCommand(RefreshData);
            NewCommand = new RelayCommand(CreateNew);
            SaveCommand = new RelayCommand(SaveUser);
            ToggleActiveCommand = new RelayCommand(ToggleActive, () => SelectedUser != null);

            RefreshData();
        }

        public string PageTitle
        {
            get { return "Пользователи"; }
        }

        public ObservableCollection<UserModel> Items { get; private set; }
        public ObservableCollection<string> Roles { get; private set; }
        public ObservableCollection<string> RoleFilters { get; private set; }
        public ObservableCollection<string> ActivityFilters { get; private set; }
        public ObservableCollection<string> GroupByOptions { get; private set; }

        public ICollectionView ItemsView
        {
            get { return _itemsView; }
            private set { SetProperty(ref _itemsView, value); }
        }

        public UserModel SelectedUser
        {
            get { return _selectedUser; }
            set
            {
                if (SetProperty(ref _selectedUser, value))
                {
                    ToggleActiveCommand.RaiseCanExecuteChanged();
                    EditUser = value == null ? CreateEmptyUser() : value.Clone();
                    EditPassword = string.Empty;
                    ConfirmPassword = string.Empty;
                }
            }
        }

        public UserModel EditUser
        {
            get { return _editUser; }
            set { SetProperty(ref _editUser, value); }
        }

        public string EditPassword
        {
            get { return _editPassword; }
            set { SetProperty(ref _editPassword, value); }
        }

        public string ConfirmPassword
        {
            get { return _confirmPassword; }
            set { SetProperty(ref _confirmPassword, value); }
        }

        public string SearchText
        {
            get { return _searchText; }
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    RefreshView();
                }
            }
        }

        public string SelectedRoleFilter
        {
            get { return _selectedRoleFilter; }
            set
            {
                if (SetProperty(ref _selectedRoleFilter, value))
                {
                    RefreshView();
                }
            }
        }

        public string SelectedActivityFilter
        {
            get { return _selectedActivityFilter; }
            set
            {
                if (SetProperty(ref _selectedActivityFilter, value))
                {
                    RefreshView();
                }
            }
        }

        public string SelectedGroupBy
        {
            get { return _selectedGroupBy; }
            set
            {
                if (SetProperty(ref _selectedGroupBy, value))
                {
                    ApplyGrouping();
                }
            }
        }

        public string SummaryText
        {
            get { return _summaryText; }
            set { SetProperty(ref _summaryText, value); }
        }

        public RelayCommand RefreshCommand { get; private set; }
        public RelayCommand NewCommand { get; private set; }
        public RelayCommand SaveCommand { get; private set; }
        public RelayCommand ToggleActiveCommand { get; private set; }

        public void RefreshData()
        {
            Items.Clear();
            foreach (var item in _services.UserService.GetAllUsers())
            {
                Items.Add(item);
            }

            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterItem;
            ApplyGrouping();
            UpdateSummary();

            if (EditUser == null)
            {
                CreateNew();
            }
        }

        private void CreateNew()
        {
            SelectedUser = null;
            EditUser = CreateEmptyUser();
            EditPassword = string.Empty;
            ConfirmPassword = string.Empty;
        }

        private void SaveUser()
        {
            if (EditUser == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(EditUser.FullName) || string.IsNullOrWhiteSpace(EditUser.Login) || string.IsNullOrWhiteSpace(EditUser.Role))
            {
                _services.DialogService.ShowWarning("Заполните ФИО, логин и роль пользователя.");
                return;
            }

            if (EditUser.Id == 0 && string.IsNullOrWhiteSpace(EditPassword))
            {
                _services.DialogService.ShowWarning("Для нового пользователя требуется пароль.");
                return;
            }

            if (!string.IsNullOrWhiteSpace(EditPassword) && EditPassword != ConfirmPassword)
            {
                _services.DialogService.ShowWarning("Пароли не совпадают.");
                return;
            }

            if (_services.UserService.LoginExists(EditUser.Login.Trim(), EditUser.Id == 0 ? (int?)null : EditUser.Id))
            {
                _services.DialogService.ShowWarning("Пользователь с таким логином уже существует.");
                return;
            }

            try
            {
                _services.UserService.SaveUser(EditUser, EditPassword, _currentUser.Role == Catalogs.RoleAdministrator);
                RefreshData();
                _services.DialogService.ShowInfo("Пользователь сохранен.");
            }
            catch (Exception ex)
            {
                _services.DialogService.ShowError("Не удалось сохранить пользователя.\n\n" + ex.Message);
            }
        }

        private void ToggleActive()
        {
            if (SelectedUser == null)
            {
                return;
            }

            var newState = !SelectedUser.IsActive;
            _services.UserService.SetUserActive(SelectedUser.Id, newState);
            RefreshData();
        }

        private bool FilterItem(object obj)
        {
            var item = obj as UserModel;
            if (item == null)
            {
                return false;
            }

            var matchesSearch = string.IsNullOrWhiteSpace(SearchText)
                || item.FullName.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.Login.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.Phone.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0;

            var matchesRole = SelectedRoleFilter == "Все" || item.Role == SelectedRoleFilter;
            var matchesActivity =
                SelectedActivityFilter == "Все"
                || (SelectedActivityFilter == "Только активные" && item.IsActive)
                || (SelectedActivityFilter == "Только заблокированные" && !item.IsActive);

            return matchesSearch && matchesRole && matchesActivity;
        }

        private void ApplyGrouping()
        {
            if (ItemsView == null)
            {
                return;
            }

            ItemsView.GroupDescriptions.Clear();
            if (SelectedGroupBy == "Роль")
            {
                ItemsView.GroupDescriptions.Add(new PropertyGroupDescription("Role"));
            }
            else if (SelectedGroupBy == "Статус")
            {
                ItemsView.GroupDescriptions.Add(new PropertyGroupDescription("ActiveState"));
            }

            RefreshView();
        }

        private void RefreshView()
        {
            if (ItemsView != null)
            {
                ItemsView.Refresh();
            }

            UpdateSummary();
        }

        private void UpdateSummary()
        {
            SummaryText = string.Format(
                "Всего: {0} | Активных: {1} | Администраторов: {2}",
                Items.Count,
                Items.Count(x => x.IsActive),
                Items.Count(x => x.Role == Catalogs.RoleAdministrator));
        }

        private static UserModel CreateEmptyUser()
        {
            return new UserModel
            {
                IsActive = true,
                Role = Catalogs.RoleTechnician
            };
        }
    }
}
