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
    public sealed class ConsumersViewModel : ViewModelBase, IPageViewModel
    {
        private readonly ApplicationContext _services;
        private ConsumerModel _selectedConsumer;
        private ConsumerModel _editConsumer;
        private string _searchText;
        private string _selectedTypeFilter;
        private string _selectedActivityFilter;
        private string _selectedGroupBy;
        private string _summaryText;
        private ICollectionView _itemsView;

        public ConsumersViewModel(ApplicationContext services, UserModel currentUser)
        {
            _services = services;
            Items = new ObservableCollection<ConsumerModel>();
            ConsumerTypes = new ObservableCollection<string>(Catalogs.ConsumerTypes);
            TypeFilters = new ObservableCollection<string>(new[] { "Все" }.Concat(Catalogs.ConsumerTypes));
            ActivityFilters = new ObservableCollection<string>(new[] { "Все", "Только активные", "Только архив" });
            GroupByOptions = new ObservableCollection<string>(new[] { "Нет", "Тип", "Статус" });

            SelectedTypeFilter = TypeFilters[0];
            SelectedActivityFilter = ActivityFilters[0];
            SelectedGroupBy = GroupByOptions[0];

            RefreshCommand = new RelayCommand(RefreshData);
            NewCommand = new RelayCommand(CreateNew);
            SaveCommand = new RelayCommand(SaveConsumer);
            ToggleActiveCommand = new RelayCommand(ToggleActive, () => SelectedConsumer != null);
            BrowseImageCommand = new RelayCommand(BrowseImage);

            RefreshData();
        }

        public string PageTitle
        {
            get { return "Потребители"; }
        }

        public ObservableCollection<ConsumerModel> Items { get; private set; }
        public ObservableCollection<string> ConsumerTypes { get; private set; }
        public ObservableCollection<string> TypeFilters { get; private set; }
        public ObservableCollection<string> ActivityFilters { get; private set; }
        public ObservableCollection<string> GroupByOptions { get; private set; }

        public ICollectionView ItemsView
        {
            get { return _itemsView; }
            private set { SetProperty(ref _itemsView, value); }
        }

        public ConsumerModel SelectedConsumer
        {
            get { return _selectedConsumer; }
            set
            {
                if (SetProperty(ref _selectedConsumer, value))
                {
                    ToggleActiveCommand.RaiseCanExecuteChanged();
                    EditConsumer = value == null ? CreateEmptyConsumer() : value.Clone();
                }
            }
        }

        public ConsumerModel EditConsumer
        {
            get { return _editConsumer; }
            set { SetProperty(ref _editConsumer, value); }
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
        public RelayCommand BrowseImageCommand { get; private set; }

        public void RefreshData()
        {
            Items.Clear();
            foreach (var item in _services.ConsumerService.GetAll())
            {
                Items.Add(item);
            }

            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterItem;
            ApplyGrouping();
            UpdateSummary();

            if (EditConsumer == null)
            {
                CreateNew();
            }
        }

        private void CreateNew()
        {
            SelectedConsumer = null;
            EditConsumer = CreateEmptyConsumer();
        }

        private void SaveConsumer()
        {
            if (EditConsumer == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(EditConsumer.ConsumerType) || string.IsNullOrWhiteSpace(EditConsumer.FullNameOrCompany))
            {
                _services.DialogService.ShowWarning("Укажите тип и наименование потребителя.");
                return;
            }

            try
            {
                _services.ConsumerService.Save(EditConsumer);
                RefreshData();
                _services.DialogService.ShowInfo("Данные потребителя сохранены.");
            }
            catch (Exception ex)
            {
                _services.DialogService.ShowError("Не удалось сохранить потребителя.\n\n" + ex.Message);
            }
        }

        private void ToggleActive()
        {
            if (SelectedConsumer == null)
            {
                return;
            }

            _services.ConsumerService.SetActive(SelectedConsumer.Id, !SelectedConsumer.IsActive);
            RefreshData();
        }

        private void BrowseImage()
        {
            if (EditConsumer == null)
            {
                return;
            }

            var path = _services.FileDialogService.SelectImagePath();
            if (!string.IsNullOrWhiteSpace(path))
            {
                EditConsumer.ImagePath = path;
                OnPropertyChanged("EditConsumer");
            }
        }

        private bool FilterItem(object obj)
        {
            var item = obj as ConsumerModel;
            if (item == null)
            {
                return false;
            }

            var matchesSearch = string.IsNullOrWhiteSpace(SearchText)
                || item.FullNameOrCompany.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.ContactPerson.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.Phone.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.Address.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0;

            var matchesType = SelectedTypeFilter == "Все" || item.ConsumerType == SelectedTypeFilter;
            var matchesActivity =
                SelectedActivityFilter == "Все"
                || (SelectedActivityFilter == "Только активные" && item.IsActive)
                || (SelectedActivityFilter == "Только архив" && !item.IsActive);

            return matchesSearch && matchesType && matchesActivity;
        }

        private void ApplyGrouping()
        {
            if (ItemsView == null)
            {
                return;
            }

            ItemsView.GroupDescriptions.Clear();
            if (SelectedGroupBy == "Тип")
            {
                ItemsView.GroupDescriptions.Add(new PropertyGroupDescription("ConsumerType"));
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
                "Всего: {0} | Активных: {1} | Юр. лиц: {2} | Изображений: {3}",
                Items.Count,
                Items.Count(x => x.IsActive),
                Items.Count(x => x.ConsumerType == "Юридическое лицо"),
                Items.Count(x => !string.IsNullOrWhiteSpace(x.ImagePath)));
        }

        private static ConsumerModel CreateEmptyConsumer()
        {
            return new ConsumerModel
            {
                IsActive = true,
                ConsumerType = Catalogs.ConsumerTypes[0]
            };
        }
    }
}
