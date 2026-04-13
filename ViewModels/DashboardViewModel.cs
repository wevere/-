using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Nastiks.Helpers;
using Nastiks.Models;
using Nastiks.Services;

namespace Nastiks.ViewModels
{
    public sealed class DashboardViewModel : ViewModelBase, IPageViewModel
    {
        private static readonly Point ChartCenter = new Point(110, 110);
        private readonly ApplicationContext _services;
        private readonly UserModel _currentUser;
        private int _totalRequests;
        private int _newRequests;
        private int _inProgressRequests;
        private int _completedRequests;
        private int _overdueRequests;
        private string _statusRingCenterText;
        private string _priorityRingCenterText;
        private string _dashboardSubtitle;
        private string _statusHighlightText;

        public DashboardViewModel(ApplicationContext services, UserModel currentUser)
        {
            _services = services;
            _currentUser = currentUser;
            RecentRequests = new ObservableCollection<RequestListItemModel>();
            StatusSlices = new ObservableCollection<ChartSliceModel>();
            PrioritySlices = new ObservableCollection<ChartSliceModel>();
            TypeBars = new ObservableCollection<ChartBarModel>();
            RefreshCommand = new RelayCommand(RefreshData);

            DashboardSubtitle = currentUser.Role == Catalogs.RoleTechnician
                ? "Оперативная картина по вашим назначенным заявкам."
                : "Единый обзор заявок, приоритетов и текущей загрузки филиала.";
        }

        public string PageTitle
        {
            get { return "Панель мониторинга"; }
        }

        public int TotalRequests
        {
            get { return _totalRequests; }
            set { SetProperty(ref _totalRequests, value); }
        }

        public int NewRequests
        {
            get { return _newRequests; }
            set { SetProperty(ref _newRequests, value); }
        }

        public int InProgressRequests
        {
            get { return _inProgressRequests; }
            set { SetProperty(ref _inProgressRequests, value); }
        }

        public int CompletedRequests
        {
            get { return _completedRequests; }
            set { SetProperty(ref _completedRequests, value); }
        }

        public int OverdueRequests
        {
            get { return _overdueRequests; }
            set { SetProperty(ref _overdueRequests, value); }
        }

        public string StatusRingCenterText
        {
            get { return _statusRingCenterText; }
            set { SetProperty(ref _statusRingCenterText, value); }
        }

        public string PriorityRingCenterText
        {
            get { return _priorityRingCenterText; }
            set { SetProperty(ref _priorityRingCenterText, value); }
        }

        public string DashboardSubtitle
        {
            get { return _dashboardSubtitle; }
            set { SetProperty(ref _dashboardSubtitle, value); }
        }

        public string StatusHighlightText
        {
            get { return _statusHighlightText; }
            set { SetProperty(ref _statusHighlightText, value); }
        }

        public ObservableCollection<RequestListItemModel> RecentRequests { get; private set; }
        public ObservableCollection<ChartSliceModel> StatusSlices { get; private set; }
        public ObservableCollection<ChartSliceModel> PrioritySlices { get; private set; }
        public ObservableCollection<ChartBarModel> TypeBars { get; private set; }
        public RelayCommand RefreshCommand { get; private set; }

        public void RefreshData()
        {
            var metrics = _services.DashboardService.GetMetrics(_currentUser);
            TotalRequests = metrics.TotalRequests;
            NewRequests = metrics.NewRequests;
            InProgressRequests = metrics.InProgressRequests;
            CompletedRequests = metrics.CompletedRequests;
            OverdueRequests = metrics.OverdueRequests;

            StatusRingCenterText = TotalRequests.ToString();
            PriorityRingCenterText = CompletedRequests.ToString();
            StatusHighlightText = BuildStatusHighlight(metrics);

            ReplaceItems(RecentRequests, metrics.RecentRequests.Take(10));
            ReplaceItems(StatusSlices, BuildDonutSlices(metrics.RequestsByStatus, GetStatusBrush, 88, 52));
            ReplaceItems(PrioritySlices, BuildDonutSlices(metrics.RequestsByPriority, GetPriorityBrush, 72, 42));
            ReplaceItems(TypeBars, BuildBarModels(metrics.RequestsByType));
        }

        private static string BuildStatusHighlight(DashboardMetricsModel metrics)
        {
            var dominantStatus = metrics.RequestsByStatus
                .OrderByDescending(item => item.Value)
                .FirstOrDefault();

            if (dominantStatus == null || dominantStatus.Value <= 0)
            {
                return "Пока нет активных заявок. После регистрации обращений здесь появится аналитика по статусам и типам работ.";
            }

            return "Доминирующий статус: " + dominantStatus.Label + ". " +
                   "Просроченных заявок: " + metrics.OverdueRequests + ", завершено: " + metrics.CompletedRequests + ".";
        }

        private static IEnumerable<ChartSliceModel> BuildDonutSlices(
            IEnumerable<AggregateValueModel> values,
            System.Func<string, Brush> colorSelector,
            double outerRadius,
            double innerRadius)
        {
            var items = values.Where(item => item.Value > 0).ToList();
            if (items.Count == 0)
            {
                items.Add(new AggregateValueModel { Label = "Нет данных", Value = 1 });
            }

            var total = items.Sum(item => item.Value);
            var currentAngle = -90.0;
            foreach (var item in items)
            {
                var sweep = total == 0 ? 0 : 360.0 * item.Value / total;
                yield return new ChartSliceModel
                {
                    Label = item.Label,
                    Value = item.Value,
                    Fill = colorSelector(item.Label),
                    Geometry = ChartGeometryHelper.CreateDonutSliceGeometry(ChartCenter, outerRadius, innerRadius, currentAngle, sweep),
                    PercentageText = total == 0 ? "0%" : ((double)item.Value / total).ToString("P0")
                };

                currentAngle += sweep;
            }
        }

        private static IEnumerable<ChartBarModel> BuildBarModels(IEnumerable<AggregateValueModel> values)
        {
            var ordered = values.Where(item => item.Value > 0).ToList();
            if (ordered.Count == 0)
            {
                ordered.Add(new AggregateValueModel { Label = "Нет данных", Value = 0 });
            }

            var maxValue = ordered.Max(item => item.Value);
            var total = ordered.Sum(item => item.Value);
            var palette = new[]
            {
                CreateBrush("#0F6A73"),
                CreateBrush("#F28C28"),
                CreateBrush("#2A9D8F"),
                CreateBrush("#D66A5B"),
                CreateBrush("#6C63FF"),
                CreateBrush("#355070")
            };

            for (var index = 0; index < ordered.Count; index++)
            {
                var item = ordered[index];
                yield return new ChartBarModel
                {
                    Label = item.Label,
                    Value = item.Value,
                    Fill = palette[index % palette.Length],
                    BarHeight = maxValue == 0 ? 18 : 28 + (160.0 * item.Value / maxValue),
                    PercentageText = total == 0 ? "0%" : ((double)item.Value / total).ToString("P0")
                };
            }
        }

        private static Brush GetStatusBrush(string status)
        {
            switch (status)
            {
                case Catalogs.RequestStatusNew:
                    return CreateBrush("#138A96");
                case Catalogs.RequestStatusAccepted:
                    return CreateBrush("#F4A261");
                case Catalogs.RequestStatusInProgress:
                    return CreateBrush("#E9C46A");
                case Catalogs.RequestStatusWaiting:
                    return CreateBrush("#C08952");
                case Catalogs.RequestStatusCompleted:
                    return CreateBrush("#2A9D8F");
                case Catalogs.RequestStatusRejected:
                    return CreateBrush("#D65A5A");
                default:
                    return CreateBrush("#94A3B8");
            }
        }

        private static Brush GetPriorityBrush(string priority)
        {
            switch (priority)
            {
                case "Низкий":
                    return CreateBrush("#8AB17D");
                case "Средний":
                    return CreateBrush("#4D96FF");
                case "Высокий":
                    return CreateBrush("#F4A261");
                case "Критический":
                    return CreateBrush("#D62839");
                default:
                    return CreateBrush("#94A3B8");
            }
        }

        private static SolidColorBrush CreateBrush(string color)
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(color);
        }

        private static void ReplaceItems<T>(ObservableCollection<T> target, IEnumerable<T> source)
        {
            target.Clear();
            foreach (var item in source)
            {
                target.Add(item);
            }
        }
    }
}
