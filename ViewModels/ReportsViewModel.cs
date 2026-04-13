using System;
using System.Collections.ObjectModel;
using Nastiks.Helpers;
using Nastiks.Models;
using Nastiks.Reports;
using Nastiks.Services;

namespace Nastiks.ViewModels
{
    public sealed class ReportsViewModel : ViewModelBase, IPageViewModel
    {
        private readonly ApplicationContext _services;
        private readonly UserModel _currentUser;
        private string _selectedReportKind;
        private DateTime _startDate;
        private DateTime _endDate;
        private string _summaryText;
        private ReportDocument _currentReport;

        public ReportsViewModel(ApplicationContext services, UserModel currentUser)
        {
            _services = services;
            _currentUser = currentUser;
            ReportKinds = new ObservableCollection<string>(Catalogs.ReportKinds);
            PreviewLines = new ObservableCollection<string>();

            SelectedReportKind = ReportKinds[0];
            StartDate = DateTime.Today.AddDays(-7);
            EndDate = DateTime.Today;

            GenerateCommand = new RelayCommand(GenerateReport);
            ExportPdfCommand = new RelayCommand(ExportPdf, () => CurrentReport != null);
            ExportCsvCommand = new RelayCommand(ExportCsv, () => CurrentReport != null);
            PrintCommand = new RelayCommand(PrintReport, () => CurrentReport != null);
        }

        public string PageTitle
        {
            get { return "Отчеты"; }
        }

        public ObservableCollection<string> ReportKinds { get; private set; }
        public ObservableCollection<string> PreviewLines { get; private set; }

        public string SelectedReportKind
        {
            get { return _selectedReportKind; }
            set { SetProperty(ref _selectedReportKind, value); }
        }

        public DateTime StartDate
        {
            get { return _startDate; }
            set { SetProperty(ref _startDate, value); }
        }

        public DateTime EndDate
        {
            get { return _endDate; }
            set { SetProperty(ref _endDate, value); }
        }

        public string SummaryText
        {
            get { return _summaryText; }
            set { SetProperty(ref _summaryText, value); }
        }

        public ReportDocument CurrentReport
        {
            get { return _currentReport; }
            set
            {
                if (SetProperty(ref _currentReport, value))
                {
                    ExportPdfCommand.RaiseCanExecuteChanged();
                    ExportCsvCommand.RaiseCanExecuteChanged();
                    PrintCommand.RaiseCanExecuteChanged();
                }
            }
        }

        public RelayCommand GenerateCommand { get; private set; }
        public RelayCommand ExportPdfCommand { get; private set; }
        public RelayCommand ExportCsvCommand { get; private set; }
        public RelayCommand PrintCommand { get; private set; }

        public void RefreshData()
        {
            if (CurrentReport != null)
            {
                BuildPreview(CurrentReport);
            }
        }

        private void GenerateReport()
        {
            if (StartDate > EndDate)
            {
                _services.DialogService.ShowWarning("Дата начала периода не может быть больше даты окончания.");
                return;
            }

            CurrentReport = _services.ReportService.Generate(SelectedReportKind, StartDate, EndDate, _currentUser);
            BuildPreview(CurrentReport);
        }

        private void ExportPdf()
        {
            var path = _services.FileDialogService.SavePdf("Report_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".pdf");
            if (!string.IsNullOrWhiteSpace(path))
            {
                _services.PdfExportService.Export(path, CurrentReport);
                _services.DialogService.ShowInfo("Отчет экспортирован в PDF.");
            }
        }

        private void ExportCsv()
        {
            var path = _services.FileDialogService.SaveCsv("Report_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv");
            if (!string.IsNullOrWhiteSpace(path))
            {
                _services.CsvExportService.Export(path, CurrentReport);
                _services.DialogService.ShowInfo("Отчет экспортирован в CSV.");
            }
        }

        private void PrintReport()
        {
            _services.PrintService.Print(CurrentReport);
        }

        private void BuildPreview(ReportDocument report)
        {
            PreviewLines.Clear();
            SummaryText = string.Join(" | ", report.SummaryLines);

            if (report.Columns.Count > 0)
            {
                PreviewLines.Add(string.Join(" | ", report.Columns));
                PreviewLines.Add(new string('-', 120));
            }

            foreach (var row in report.Rows)
            {
                PreviewLines.Add(string.Join(" | ", row));
            }
        }
    }
}
