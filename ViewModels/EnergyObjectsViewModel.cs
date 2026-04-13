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
    public sealed class EnergyObjectsViewModel : ViewModelBase, IPageViewModel
    {
        private readonly ApplicationContext _services;
        private EnergyObjectModel _selectedItem;
        private EnergyObjectModel _editItem;
        private string _searchText;
        private string _selectedTypeFilter;
        private string _selectedCategoryFilter;
        private string _selectedActivityFilter;
        private string _selectedGroupBy;
        private string _summaryText;
        private ICollectionView _itemsView;

        public EnergyObjectsViewModel(ApplicationContext services, UserModel currentUser)
        {
            _services = services;
            Items = new ObservableCollection<EnergyObjectModel>();
            Consumers = new ObservableCollection<ConsumerModel>();
            ObjectTypes = new ObservableCollection<string>(Catalogs.ObjectTypes);
            Categories = new ObservableCollection<string>(Catalogs.Categories);
            TypeFilters = new ObservableCollection<string>(new[] { "Все" }.Concat(Catalogs.ObjectTypes));
            CategoryFilters = new ObservableCollection<string>(new[] { "Все" }.Concat(Catalogs.Categories));
            ActivityFilters = new ObservableCollection<string>(new[] { "Все", "Только активные", "Только архив" });
            GroupByOptions = new ObservableCollection<string>(new[] { "Нет", "Тип", "Категория", "Потребитель" });

            SelectedTypeFilter = TypeFilters[0];
            SelectedCategoryFilter = CategoryFilters[0];
            SelectedActivityFilter = ActivityFilters[0];
            SelectedGroupBy = GroupByOptions[0];

            RefreshCommand = new RelayCommand(RefreshData);
            NewCommand = new RelayCommand(CreateNew);
            SaveCommand = new RelayCommand(SaveItem);
            ToggleActiveCommand = new RelayCommand(ToggleActive, () => SelectedItem != null);
            BrowseImageCommand = new RelayCommand(BrowseImage);

            RefreshData();
        }

        public string PageTitle
        {
            get { return "Объекты электроснабжения"; }
        }

        public ObservableCollection<EnergyObjectModel> Items { get; private set; }
        public ObservableCollection<ConsumerModel> Consumers { get; private set; }
        public ObservableCollection<string> ObjectTypes { get; private set; }
        public ObservableCollection<string> Categories { get; private set; }
        public ObservableCollection<string> TypeFilters { get; private set; }
        public ObservableCollection<string> CategoryFilters { get; private set; }
        public ObservableCollection<string> ActivityFilters { get; private set; }
        public ObservableCollection<string> GroupByOptions { get; private set; }

        public ICollectionView ItemsView
        {
            get { return _itemsView; }
            private set { SetProperty(ref _itemsView, value); }
        }

        public EnergyObjectModel SelectedItem
        {
            get { return _selectedItem; }
            set
            {
                if (SetProperty(ref _selectedItem, value))
                {
                    ToggleActiveCommand.RaiseCanExecuteChanged();
                    EditItem = value == null ? CreateEmptyItem() : value.Clone();
                }
            }
        }

        public EnergyObjectModel EditItem
        {
            get { return _editItem; }
            set { SetProperty(ref _editItem, value); }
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

        public string SelectedCategoryFilter
        {
            get { return _selectedCategoryFilter; }
            set
            {
                if (SetProperty(ref _selectedCategoryFilter, value))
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
            Consumers.Clear();
            foreach (var consumer in _services.ConsumerService.GetAll().Where(x => x.IsActive))
            {
                Consumers.Add(consumer);
            }

            Items.Clear();
            foreach (var item in _services.EnergyObjectService.GetAll())
            {
                Items.Add(item);
            }

            ItemsView = CollectionViewSource.GetDefaultView(Items);
            ItemsView.Filter = FilterItem;
            ApplyGrouping();
            UpdateSummary();

            if (EditItem == null)
            {
                CreateNew();
            }
        }

        private void CreateNew()
        {
            SelectedItem = null;
            EditItem = CreateEmptyItem();
            if (Consumers.Count > 0)
            {
                EditItem.ConsumerId = Consumers[0].Id;
                EditItem.ConsumerName = Consumers[0].FullNameOrCompany;
            }
        }

        private void SaveItem()
        {
            if (EditItem == null)
            {
                return;
            }

            if (EditItem.ConsumerId == 0 || string.IsNullOrWhiteSpace(EditItem.ObjectName) || string.IsNullOrWhiteSpace(EditItem.ObjectType))
            {
                _services.DialogService.ShowWarning("Укажите потребителя, название объекта и тип объекта.");
                return;
            }

            try
            {
                _services.EnergyObjectService.Save(EditItem);
                RefreshData();
                _services.DialogService.ShowInfo("Данные объекта сохранены.");
            }
            catch (Exception ex)
            {
                _services.DialogService.ShowError("Не удалось сохранить объект.\n\n" + ex.Message);
            }
        }

        private void ToggleActive()
        {
            if (SelectedItem == null)
            {
                return;
            }

            _services.EnergyObjectService.SetActive(SelectedItem.Id, !SelectedItem.IsActive);
            RefreshData();
        }

        private void BrowseImage()
        {
            if (EditItem == null)
            {
                return;
            }

            var path = _services.FileDialogService.SelectImagePath();
            if (!string.IsNullOrWhiteSpace(path))
            {
                EditItem.ImagePath = path;
                OnPropertyChanged("EditItem");
            }
        }

        private bool FilterItem(object obj)
        {
            var item = obj as EnergyObjectModel;
            if (item == null)
            {
                return false;
            }

            var matchesSearch = string.IsNullOrWhiteSpace(SearchText)
                || item.ObjectName.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.ConsumerName.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0
                || item.Address.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase) >= 0;

            var matchesType = SelectedTypeFilter == "Все" || item.ObjectType == SelectedTypeFilter;
            var matchesCategory = SelectedCategoryFilter == "Все" || item.Category == SelectedCategoryFilter;
            var matchesActivity =
                SelectedActivityFilter == "Все"
                || (SelectedActivityFilter == "Только активные" && item.IsActive)
                || (SelectedActivityFilter == "Только архив" && !item.IsActive);

            return matchesSearch && matchesType && matchesCategory && matchesActivity;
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
                ItemsView.GroupDescriptions.Add(new PropertyGroupDescription("ObjectType"));
            }
            else if (SelectedGroupBy == "Категория")
            {
                ItemsView.GroupDescriptions.Add(new PropertyGroupDescription("Category"));
            }
            else if (SelectedGroupBy == "Потребитель")
            {
                ItemsView.GroupDescriptions.Add(new PropertyGroupDescription("ConsumerName"));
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
                "Всего: {0} | Активных: {1} | Средняя мощность: {2:F1} кВт | С изображением: {3}",
                Items.Count,
                Items.Count(x => x.IsActive),
                Items.Count == 0 ? 0 : Items.Average(x => x.PowerCapacity),
                Items.Count(x => !string.IsNullOrWhiteSpace(x.ImagePath)));
        }

        private static EnergyObjectModel CreateEmptyItem()
        {
            return new EnergyObjectModel
            {
                IsActive = true,
                ObjectType = Catalogs.ObjectTypes[0],
                Category = Catalogs.Categories[0]
            };
        }
    }
}
