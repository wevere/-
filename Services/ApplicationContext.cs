using Nastiks.Configuration;
using Nastiks.Data;

namespace Nastiks.Services
{
    public sealed class ApplicationContext
    {
        public ApplicationContext()
        {
            ConnectionSettingsService = new ConnectionSettingsService();
            DialogService = new DialogService();
            FileDialogService = new FileDialogService();
            SessionService = new SessionService();
            ConnectionSetupService = new ConnectionSetupService(ConnectionSettingsService);
            ReloadDatabaseServices();
        }

        public ConnectionSettingsService ConnectionSettingsService { get; private set; }
        public ConnectionSetupService ConnectionSetupService { get; private set; }
        public DialogService DialogService { get; private set; }
        public FileDialogService FileDialogService { get; private set; }
        public SessionService SessionService { get; private set; }
        public SqlConnectionFactory ConnectionFactory { get; private set; }
        public AuthService AuthService { get; private set; }
        public UserService UserService { get; private set; }
        public ConsumerService ConsumerService { get; private set; }
        public EnergyObjectService EnergyObjectService { get; private set; }
        public RequestService RequestService { get; private set; }
        public WorkLogService WorkLogService { get; private set; }
        public DashboardService DashboardService { get; private set; }
        public ReportService ReportService { get; private set; }
        public CsvExportService CsvExportService { get; private set; }
        public PdfExportService PdfExportService { get; private set; }
        public PrintService PrintService { get; private set; }
        public BackupService BackupService { get; private set; }

        public void ReloadDatabaseServices()
        {
            ConnectionFactory = new SqlConnectionFactory(ConnectionSettingsService);
            AuthService = new AuthService(ConnectionFactory);
            UserService = new UserService(ConnectionFactory);
            ConsumerService = new ConsumerService(ConnectionFactory);
            EnergyObjectService = new EnergyObjectService(ConnectionFactory);
            RequestService = new RequestService(ConnectionFactory);
            WorkLogService = new WorkLogService(ConnectionFactory);
            DashboardService = new DashboardService(ConnectionFactory);
            ReportService = new ReportService(ConnectionFactory);
            CsvExportService = new CsvExportService();
            PdfExportService = new PdfExportService();
            PrintService = new PrintService();
            BackupService = new BackupService(ConnectionFactory, ConnectionSettingsService);
        }
    }
}
