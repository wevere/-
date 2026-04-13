using System.Collections.Generic;

namespace Nastiks.Helpers
{
    public static class Catalogs
    {
        public const string RoleAdministrator = "Администратор";
        public const string RoleDispatcher = "Диспетчер";
        public const string RoleTechnician = "Исполнитель";

        public const string AuthModeWindows = "Windows Authentication";
        public const string AuthModeSqlServer = "SQL Server Authentication";

        public const string RequestStatusNew = "Новая";
        public const string RequestStatusAccepted = "Принята";
        public const string RequestStatusInProgress = "В работе";
        public const string RequestStatusWaiting = "Ожидает";
        public const string RequestStatusCompleted = "Выполнена";
        public const string RequestStatusRejected = "Отклонена";

        public static readonly IReadOnlyList<string> Roles = new List<string>
        {
            RoleAdministrator,
            RoleDispatcher,
            RoleTechnician
        };

        public static readonly IReadOnlyList<string> PublicRegistrationRoles = new List<string>
        {
            RoleDispatcher,
            RoleTechnician
        };

        public static readonly IReadOnlyList<string> AuthenticationModes = new List<string>
        {
            AuthModeWindows,
            AuthModeSqlServer
        };

        public static readonly IReadOnlyList<string> ConsumerTypes = new List<string>
        {
            "Физическое лицо",
            "Юридическое лицо",
            "Бюджетная организация"
        };

        public static readonly IReadOnlyList<string> ObjectTypes = new List<string>
        {
            "Жилой дом",
            "Производственный объект",
            "Офис/административное здание",
            "Подстанция",
            "Линия электроснабжения",
            "Прочий объект"
        };

        public static readonly IReadOnlyList<string> Categories = new List<string>
        {
            "I",
            "II",
            "III"
        };

        public static readonly IReadOnlyList<string> RequestTypes = new List<string>
        {
            "Подключение",
            "Техническое обслуживание",
            "Аварийная заявка",
            "Проверка учета",
            "Ремонт",
            "Прочее"
        };

        public static readonly IReadOnlyList<string> RequestStatuses = new List<string>
        {
            RequestStatusNew,
            RequestStatusAccepted,
            RequestStatusInProgress,
            RequestStatusWaiting,
            RequestStatusCompleted,
            RequestStatusRejected
        };

        public static readonly IReadOnlyList<string> RequestPriorities = new List<string>
        {
            "Низкий",
            "Средний",
            "Высокий",
            "Критический"
        };

        public static readonly IReadOnlyList<string> WorkActionTypes = new List<string>
        {
            "Комментарий",
            "Выезд",
            "Осмотр",
            "Подключение",
            "Ремонт",
            "Проверка",
            "Завершение"
        };

        public static readonly IReadOnlyList<string> ReportKinds = new List<string>
        {
            "Оперативный отчет: заявки за период",
            "Оперативный отчет: просроченные заявки",
            "Аналитический отчет: распределение по статусам",
            "Аналитический отчет: рейтинг исполнителей"
        };
    }
}
