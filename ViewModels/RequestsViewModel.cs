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
    public sealed class RequestsViewModel : ViewModelBase, IPageViewModel
    {
        private readonly ApplicationContext _services;
        private readonly UserModel _currentUser;
        private RequestListItemModel _selectedItem;
        private string _searchText;
        private string _selectedStatusFilter;
        private string _selectedTypeFilter;
        private string _selectedAssigneeFilter;
        private string _selectedGroupBy;
        private string _summaryText;
        private ICollectionView _itemsView;

        public RequestsViewModel(ApplicationContext services, UserModel currentUser)
        {
            _services = services;
            _currentUser = currentUser;
            Items = new ObservableCollection<RequestListItemModel>();
            StatusFilters = new ObservableCollection<string>(new[] { "Все" }.Concat(Catalogs.RequestStatuses));
            TypeFilters = new ObservableCollection<string>(new[] { "Все" }.Concat(Catalogs.RequestTypes));
            AssigneeFilters = new ObservableCollection<string>();
            GroupByOptions = new ObservableCollection<string>(new[] { "Нет", "Статус", "Тип", "Исполнитель" });

            SelectedStatusFilter = StatusFilters[0];
            SelectedTypeFilter = TypeFilters[0];
            SelectedGroupBy = GroupByOptions[0];

            RefreshCommand = new RelayCommand(RefreshData);
            NewCommand = new RelayCommand(() => RequestCardRequested?.Invoke(null), () => _currentUser.Role != Catalogs.RoleTechnician);
            OpenSelectedCommand = new RelayCommand(OpenSelected, () => SelectedItem != null);
            ArchiveCommand = new RelayCommand(ArchiveSelected, () => SelectedItem != null && _currentUser.Role != Catalogs.RoleTechnician);

            RefreshData();
        }

        public event Action<int?> RequestCardRequested;

        public string PageTitle
        {
            get { return "Заявки"; }
        }

        public ObservableCollection<RequestListItemModel> Items { get; private set; }
        public ObservableCollection<string> StatusFilters { get; private set; }
        public ObservableCollection<string> TypeFilters { get; private set; }
        public ObservableCollection<string> AssigneeFilters { get; private set; }
        public ObservableCollection<string> GroupByOptions { get; private set; }

        public ICollectionView ItemsView
        {
            get { return _itemsView; }
            private set { SetProperty(ref _itemsView, value); }
        }

        public RequestListItemModel SelectedItem
        {
            get { return _selectedItem; }
            set
            {
                if (SetProperty(ref _selectedItem, value))
                {
                    OpenSelectedCommand.RaiseCanExecuteChanged();
                    ArchiveCommand.RaiseCanExecuteChanged();
                }
            }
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

        public string SelectedStatusFilter
        {
            get { return _selectedStatusFilter; }
            set
            {
                if (SetProperty(ref _selectedStatusFilter, value))
                {
                    RefreshView();
                }
            }
        }

        public string SelectedTypeFilter
        {
            get { return _selectedTypeFilter; }
            set
            {
                if (SetProperty(ref _selectedTypeFilter, value))
                {
                    RefreshView();
                }
            }
        }

        public string SelectedAssigneeFilter
        {
            get { return _selectedAssigneeFilter; }
            set
            {
                if (SetProperty(ref _selectedAssigneeFilter, value))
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
        public RelayCommand OpenSelectedCommand { get; private set; }
        public RelayCommand ArchiveCommand { get; private set; }

        public void RefreshData()
        {
            Items.Clear();
            foreach (var item in _services.RequestService.GetRequests(_currentUser))
            {
                Items.Add(item);
            }

            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterItem;

            AssigneeFilters.Clear();
            AssigneeFilters.Add("Все");
            foreach (var assignee in Items.Select(x => x.AssignedToName).Distinct().OrderBy(x => x))
            {
                AssigneeFilters.Add(assignee);
            }

            if (string.IsNullOrWhiteSpace(SelectedAssigneeFilter))
            {
                SelectedAssigneeFilter = AssigneeFilters[0];
            }

            ApplyGrouping();
            UpdateSummary();
        }

        private void OpenSelected()
        {
            if (SelectedItem != null)
            {
                RequestCardRequested?.Invoke(SelectedItem.Id);
            }
        }

        private void ArchiveSelected()
        {
            if (SelectedItem == null)
            {
                return;
            }

            if (_services.DialogService.Confirm("Перевести выбранную заявку в архив?"))
            {
                _services.RequestService.Archive(SelectedItem.Id);
                RefreshData();
            }
        }

        private bool FilterItem(object obj)
        {
            var item = obj as RequestListItemModel;
            if (item == null)
            {
                return false;
            }

            var matchesSearch = string.IsNullOrWhiteSpace(SearchText)
                || item.RequestNumber.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.Title.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.ConsumerName.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.EnergyObjectName.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0;

            var matchesStatus = SelectedStatusFilter == "Все" || item.Status == SelectedStatusFilter;
            var matchesType = SelectedTypeFilter == "Все" || item.RequestType == SelectedTypeFilter;
            var matchesAssignee = string.IsNullOrWhiteSpace(SelectedAssigneeFilter) || SelectedAssigneeFilter == "Все" || item.AssignedToName == SelectedAssigneeFilter;

            return matchesSearch && matchesStatus && matchesType && matchesAssignee;
        }

        private void ApplyGrouping()
        {
            if (ItemsView == null)
            {
                return;
            }

            ItemsView.GroupDescriptions.Clear();
            if (SelectedGroupBy == "Статус")
            {
                ItemsView.GroupDescriptions.Add(new PropertyGroupDescription("Status"));
            }
            else if (SelectedGroupBy == "Тип")
            {
                ItemsView.GroupDescriptions.Add(new PropertyGroupDescription("RequestType"));
            }
            else if (SelectedGroupBy == "Исполнитель")
            {
                ItemsView.GroupDescriptions.Add(new PropertyGroupDescription("AssignedToName"));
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
            var filtered = ItemsView == null
                ? Items.ToList()
                : ItemsView.Cast<object>().OfType<RequestListItemModel>().ToList();

            SummaryText = string.Format(
                "Всего: {0} | Новые: {1} | В работе: {2} | Выполнено: {3} | Просрочено: {4}",
                filtered.Count,
                filtered.Count(x => x.Status == Catalogs.RequestStatusNew),
                filtered.Count(x => x.Status == Catalogs.RequestStatusAccepted || x.Status == Catalogs.RequestStatusInProgress || x.Status == Catalogs.RequestStatusWaiting),
                filtered.Count(x => x.Status == Catalogs.RequestStatusCompleted),
                filtered.Count(x => x.IsOverdue));
        }
    }
}
