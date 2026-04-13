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
    public sealed class WorkLogsViewModel : ViewModelBase, IPageViewModel
    {
        private readonly ApplicationContext _services;
        private readonly UserModel _currentUser;
        private string _searchText;
        private string _selectedRequestFilter;
        private string _selectedUserFilter;
        private DateTime? _startDate;
        private DateTime? _endDate;
        private string _summaryText;
        private ICollectionView _itemsView;

        public WorkLogsViewModel(ApplicationContext services, UserModel currentUser)
        {
            _services = services;
            _currentUser = currentUser;
            Items = new ObservableCollection<WorkLogModel>();
            RequestFilters = new ObservableCollection<string>();
            UserFilters = new ObservableCollection<string>();

            RefreshCommand = new RelayCommand(RefreshData);
            StartDate = DateTime.Today.AddDays(-7);
            EndDate = DateTime.Today;

            RefreshData();
        }

        public string PageTitle
        {
            get { return "Журнал работ"; }
        }

        public ObservableCollection<WorkLogModel> Items { get; private set; }
        public ObservableCollection<string> RequestFilters { get; private set; }
        public ObservableCollection<string> UserFilters { get; private set; }

        public ICollectionView ItemsView
        {
            get { return _itemsView; }
            private set { SetProperty(ref _itemsView, value); }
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

        public string SelectedRequestFilter
        {
            get { return _selectedRequestFilter; }
            set
            {
                if (SetProperty(ref _selectedRequestFilter, value))
                {
                    RefreshView();
                }
            }
        }

        public string SelectedUserFilter
        {
            get { return _selectedUserFilter; }
            set
            {
                if (SetProperty(ref _selectedUserFilter, value))
                {
                    RefreshView();
                }
            }
        }

        public DateTime? StartDate
        {
            get { return _startDate; }
            set
            {
                if (SetProperty(ref _startDate, value))
                {
                    RefreshView();
                }
            }
        }

        public DateTime? EndDate
        {
            get { return _endDate; }
            set
            {
                if (SetProperty(ref _endDate, value))
                {
                    RefreshView();
                }
            }
        }

        public string SummaryText
        {
            get { return _summaryText; }
            set { SetProperty(ref _summaryText, value); }
        }

        public RelayCommand RefreshCommand { get; private set; }

        public void RefreshData()
        {
            Items.Clear();
            var source = _services.WorkLogService.GetAll();
            if (_currentUser.Role == Catalogs.RoleTechnician)
            {
                source = source.Where(x => x.UserId == _currentUser.Id).ToList();
            }

            foreach (var item in source)
            {
                Items.Add(item);
            }

            RequestFilters.Clear();
            RequestFilters.Add("Все");
            foreach (var request in Items.Select(x => x.RequestNumber).Distinct().OrderBy(x => x))
            {
                RequestFilters.Add(request);
            }

            UserFilters.Clear();
            UserFilters.Add("Все");
            foreach (var user in Items.Select(x => x.UserFullName).Distinct().OrderBy(x => x))
            {
                UserFilters.Add(user);
            }

            if (string.IsNullOrWhiteSpace(SelectedRequestFilter))
            {
                SelectedRequestFilter = RequestFilters[0];
            }

            if (string.IsNullOrWhiteSpace(SelectedUserFilter))
            {
                SelectedUserFilter = UserFilters[0];
            }

            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterItem;
            ItemsView.GroupDescriptions.Clear();
            ItemsView.GroupDescriptions.Add(new PropertyGroupDescription("ActionType"));
            RefreshView();
        }

        private bool FilterItem(object obj)
        {
            var item = obj as WorkLogModel;
            if (item == null)
            {
                return false;
            }

            var matchesSearch = string.IsNullOrWhiteSpace(SearchText)
                || item.CommentText.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.ActionType.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0;

            var matchesRequest = string.IsNullOrWhiteSpace(SelectedRequestFilter) || SelectedRequestFilter == "Все" || item.RequestNumber == SelectedRequestFilter;
            var matchesUser = string.IsNullOrWhiteSpace(SelectedUserFilter) || SelectedUserFilter == "Все" || item.UserFullName == SelectedUserFilter;
            var matchesDate = (!StartDate.HasValue || item.CreatedAt.Date >= StartDate.Value.Date)
                && (!EndDate.HasValue || item.CreatedAt.Date <= EndDate.Value.Date);

            return matchesSearch && matchesRequest && matchesUser && matchesDate;
        }

        private void RefreshView()
        {
            if (ItemsView != null)
            {
                ItemsView.Refresh();
            }

            var filtered = ItemsView == null
                ? Items.ToList()
                : ItemsView.Cast<object>().OfType<WorkLogModel>().ToList();

            SummaryText = string.Format(
                "Записей: {0} | Итоговых: {1} | Период: {2:dd.MM.yyyy} - {3:dd.MM.yyyy}",
                filtered.Count,
                filtered.Count(x => x.IsFinal),
                StartDate ?? DateTime.Today,
                EndDate ?? DateTime.Today);
        }
    }
}
