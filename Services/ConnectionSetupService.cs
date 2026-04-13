using System;
using System.Data.SqlClient;
using System.IO;
using System.Threading;
using Nastiks.Configuration;
using Nastiks.Data;
using Nastiks.Helpers;

namespace Nastiks.Services
{
    public sealed class ConnectionSetupService
    {
        private const string DefaultAdminFullName = "Системный администратор";
        private const string DefaultAdminLogin = "admin";
        private const string DefaultDemoPassword = "demo123";
        private const string DefaultAdminPhone = "+7 (8452) 00-00-01";

        private readonly ConnectionSettingsService _settingsService;

        public ConnectionSetupService(ConnectionSettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        public bool HasUsableConnection(out string message)
        {
            message = string.Empty;
            var settings = _settingsService.Load();
            if (settings == null)
            {
                message = "Локальная строка подключения не найдена.";
                return false;
            }

            var result = ProbeDatabaseConnection(settings);
            message = result.Message;
            return result.IsSuccess;
        }

        public ConnectionProbeResult ProbeDatabaseConnection(ConnectionSettings settings)
        {
            if (settings == null
                || string.IsNullOrWhiteSpace(settings.ServerName)
                || string.IsNullOrWhiteSpace(settings.DatabaseName))
            {
                return ConnectionProbeResult.Fail("Параметры подключения заполнены не полностью.");
            }

            try
            {
                var factory = new SqlConnectionFactory(_settingsService);
                using (var masterConnection = factory.CreateMasterConnection(settings))
                {
                    masterConnection.Open();

                    using (var existsCommand = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @dbName", masterConnection))
                    {
                        existsCommand.Parameters.AddWithValue("@dbName", settings.DatabaseName);
                        var exists = (int)existsCommand.ExecuteScalar() > 0;
                        if (!exists)
                        {
                            return ConnectionProbeResult.Fail("Указанная база данных не существует на выбранном сервере.");
                        }
                    }
                }

                using (var appConnection = factory.CreateConnection(settings))
                {
                    appConnection.Open();

                    using (var tablesCommand = new SqlCommand(
                        "SELECT COUNT(*) FROM sys.tables WHERE name IN ('Users','Consumers','EnergyObjects','Requests','WorkLogs')",
                        appConnection))
                    {
                        var tableCount = (int)tablesCommand.ExecuteScalar();
                        if (tableCount < 5)
                        {
                            return ConnectionProbeResult.Fail("База данных доступна, но структура приложения еще не создана полностью.");
                        }
                    }
                }

                return ConnectionProbeResult.Success("Подключение успешно проверено.");
            }
            catch (SqlException ex)
            {
                return ConnectionProbeResult.Fail(
                    "Не удалось подключиться к серверу MSSQL. Проверьте имя сервера, доступность SQL Server и учетные данные.",
                    ex.Message);
            }
            catch (Exception ex)
            {
                return ConnectionProbeResult.Fail("Проверка подключения завершилась с ошибкой.", ex.Message);
            }
        }

        public ConnectionProbeResult CreateDatabase(ConnectionSettings settings)
        {
            try
            {
                var factory = new SqlConnectionFactory(_settingsService);
                using (var masterConnection = factory.CreateMasterConnection(settings))
                {
                    masterConnection.Open();

                    using (var existsCommand = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @dbName", masterConnection))
                    {
                        existsCommand.Parameters.AddWithValue("@dbName", settings.DatabaseName);
                        if ((int)existsCommand.ExecuteScalar() > 0)
                        {
                            return ConnectionProbeResult.Fail("База данных с таким именем уже существует.");
                        }
                    }

                    using (var createCommand = new SqlCommand("CREATE DATABASE [" + EscapeDatabaseName(settings.DatabaseName) + "]", masterConnection))
                    {
                        createCommand.ExecuteNonQuery();
                    }
                }

                var scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "SqlScripts", "CreateSchema.sql");
                var script = SqlScriptExecutor.LoadScript(scriptPath);

                for (var attempt = 0; attempt < 10; attempt++)
                {
                    try
                    {
                        using (var appConnection = factory.CreateConnection(settings))
                        {
                            appConnection.Open();
                            SqlScriptExecutor.ExecuteBatches(appConnection, script);

                            using (var transaction = appConnection.BeginTransaction())
                            {
                                SeedDemoData(appConnection, transaction);
                                transaction.Commit();
                            }
                        }

                        return ConnectionProbeResult.Success(BuildCreatedDatabaseMessage());
                    }
                    catch (SqlException)
                    {
                        Thread.Sleep(500);
                    }
                }

                return ConnectionProbeResult.Fail("База данных создана, но структура не была инициализирована. Повторите попытку.");
            }
            catch (SqlException ex)
            {
                return ConnectionProbeResult.Fail(
                    "Не удалось создать базу данных. Проверьте права пользователя SQL Server и доступность сервера.",
                    ex.Message);
            }
            catch (Exception ex)
            {
                return ConnectionProbeResult.Fail("Создание базы данных завершилось с ошибкой.", ex.Message);
            }
        }

        public void SaveSettings(ConnectionSettings settings)
        {
            _settingsService.Save(settings);
        }

        private static void SeedDemoData(SqlConnection connection, SqlTransaction transaction)
        {
            var adminId = InsertUser(
                connection,
                transaction,
                DefaultAdminFullName,
                DefaultAdminLogin,
                DefaultDemoPassword,
                Catalogs.RoleAdministrator,
                DefaultAdminPhone);

            var dispatcherId = InsertUser(
                connection,
                transaction,
                "Петрова Анна Сергеевна",
                "dispatcher",
                DefaultDemoPassword,
                Catalogs.RoleDispatcher,
                "+7 (8452) 10-20-30");

            var technician1Id = InsertUser(
                connection,
                transaction,
                "Смирнов Дмитрий Олегович",
                "technician1",
                DefaultDemoPassword,
                Catalogs.RoleTechnician,
                "+7 (8452) 10-20-31");

            var technician2Id = InsertUser(
                connection,
                transaction,
                "Кузнецов Павел Игоревич",
                "technician2",
                DefaultDemoPassword,
                Catalogs.RoleTechnician,
                "+7 (8452) 10-20-32");

            var consumer1Id = InsertConsumer(
                connection,
                transaction,
                "Юридическое лицо",
                "ООО \"ВолгаЭнергоСервис\"",
                "Лебедев Сергей Николаевич",
                "+7 (8452) 55-10-10",
                "office@volga-energy.local",
                "г. Саратов, ул. Московская, 12");

            var consumer2Id = InsertConsumer(
                connection,
                transaction,
                "Физическое лицо",
                "Иванов Алексей Петрович",
                "Иванов Алексей Петрович",
                "+7 (927) 111-22-33",
                "ivanov@test.local",
                "г. Энгельс, ул. Степная, 8");

            var consumer3Id = InsertConsumer(
                connection,
                transaction,
                "Бюджетная организация",
                "МБОУ СОШ № 14",
                "Крылова Марина Викторовна",
                "+7 (8452) 44-77-11",
                "school14@test.local",
                "г. Саратов, ул. Школьная, 5");

            var object1Id = InsertEnergyObject(
                connection,
                transaction,
                consumer1Id,
                "Складской комплекс №1",
                "г. Саратов, ул. Московская, 12",
                "Производственный объект",
                150M,
                "II",
                "Требуется контроль вводного щита.");

            var object2Id = InsertEnergyObject(
                connection,
                transaction,
                consumer2Id,
                "Частный дом Иванова",
                "г. Энгельс, ул. Степная, 8",
                "Жилой дом",
                15M,
                "III",
                "Подключение нового ввода 0,4 кВ.");

            var object3Id = InsertEnergyObject(
                connection,
                transaction,
                consumer3Id,
                "Корпус начальной школы",
                "г. Саратов, ул. Школьная, 5",
                "Офис/административное здание",
                85M,
                "I",
                "Регулярное техническое обслуживание.");

            var request1Id = InsertRequest(
                connection,
                transaction,
                "REQ-DEMO-0001",
                object1Id,
                "Аварийная заявка",
                "Пропадание напряжения на складе",
                "Потребитель сообщил о пропадании напряжения на одной из линий склада.",
                Catalogs.RequestStatusInProgress,
                "Высокий",
                DateTime.Now.AddDays(-1),
                DateTime.Today.AddDays(1),
                adminId,
                technician1Id,
                null);

            var request2Id = InsertRequest(
                connection,
                transaction,
                "REQ-DEMO-0002",
                object2Id,
                "Подключение",
                "Подключение нового частного дома",
                "Необходимо выполнить проверку точки подключения и оформить акт.",
                Catalogs.RequestStatusNew,
                "Средний",
                DateTime.Now.AddHours(-6),
                DateTime.Today.AddDays(3),
                dispatcherId,
                technician2Id,
                null);

            var request3Id = InsertRequest(
                connection,
                transaction,
                "REQ-DEMO-0003",
                object3Id,
                "Техническое обслуживание",
                "Плановый осмотр школьного корпуса",
                "Проверка состояния вводно-распределительного устройства и журналов.",
                Catalogs.RequestStatusCompleted,
                "Низкий",
                DateTime.Now.AddDays(-4),
                DateTime.Today.AddDays(-2),
                dispatcherId,
                technician1Id,
                "Осмотр выполнен, замечаний не выявлено.");

            InsertWorkLog(
                connection,
                transaction,
                request1Id,
                technician1Id,
                "Выезд",
                "Бригада выехала на объект, выполняется диагностика линии.",
                DateTime.Now.AddHours(-4),
                false);

            InsertWorkLog(
                connection,
                transaction,
                request2Id,
                dispatcherId,
                "Комментарий",
                "Заявка зарегистрирована и направлена исполнителю для предварительной проверки.",
                DateTime.Now.AddHours(-2),
                false);

            InsertWorkLog(
                connection,
                transaction,
                request3Id,
                technician1Id,
                "Завершение",
                "Плановый осмотр завершен, оборудование работает в штатном режиме.",
                DateTime.Now.AddDays(-2),
                true);
        }

        private static int InsertUser(SqlConnection connection, SqlTransaction transaction, string fullName, string login, string password, string role, string phone)
        {
            using (var command = new SqlCommand(
                @"INSERT INTO Users (FullName, Login, PasswordHash, Role, Phone, IsActive, CreatedAt)
                  VALUES (@fullName, @login, @passwordHash, @role, @phone, 1, GETDATE());
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                connection,
                transaction))
            {
                command.Parameters.AddWithValue("@fullName", fullName);
                command.Parameters.AddWithValue("@login", login);
                command.Parameters.AddWithValue("@passwordHash", PasswordHasher.Hash(password));
                command.Parameters.AddWithValue("@role", role);
                command.Parameters.AddWithValue("@phone", phone);
                return (int)command.ExecuteScalar();
            }
        }

        private static int InsertConsumer(SqlConnection connection, SqlTransaction transaction, string type, string name, string contactPerson, string phone, string email, string address)
        {
            using (var command = new SqlCommand(
                @"INSERT INTO Consumers (ConsumerType, FullNameOrCompany, ContactPerson, Phone, Email, Address, ImagePath, IsActive)
                  VALUES (@type, @name, @contactPerson, @phone, @email, @address, NULL, 1);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                connection,
                transaction))
            {
                command.Parameters.AddWithValue("@type", type);
                command.Parameters.AddWithValue("@name", name);
                command.Parameters.AddWithValue("@contactPerson", contactPerson);
                command.Parameters.AddWithValue("@phone", phone);
                command.Parameters.AddWithValue("@email", email);
                command.Parameters.AddWithValue("@address", address);
                return (int)command.ExecuteScalar();
            }
        }

        private static int InsertEnergyObject(SqlConnection connection, SqlTransaction transaction, int consumerId, string objectName, string address, string objectType, decimal powerCapacity, string category, string notes)
        {
            using (var command = new SqlCommand(
                @"INSERT INTO EnergyObjects (ConsumerId, ObjectName, Address, ObjectType, PowerCapacity, Category, Notes, ImagePath, IsActive)
                  VALUES (@consumerId, @objectName, @address, @objectType, @powerCapacity, @category, @notes, NULL, 1);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                connection,
                transaction))
            {
                command.Parameters.AddWithValue("@consumerId", consumerId);
                command.Parameters.AddWithValue("@objectName", objectName);
                command.Parameters.AddWithValue("@address", address);
                command.Parameters.AddWithValue("@objectType", objectType);
                command.Parameters.AddWithValue("@powerCapacity", powerCapacity);
                command.Parameters.AddWithValue("@category", category);
                command.Parameters.AddWithValue("@notes", notes);
                return (int)command.ExecuteScalar();
            }
        }

        private static int InsertRequest(
            SqlConnection connection,
            SqlTransaction transaction,
            string requestNumber,
            int energyObjectId,
            string requestType,
            string title,
            string description,
            string status,
            string priority,
            DateTime createdAt,
            DateTime plannedDate,
            int createdByUserId,
            int assignedToUserId,
            string resultComment)
        {
            using (var command = new SqlCommand(
                @"INSERT INTO Requests
                  (RequestNumber, EnergyObjectId, RequestType, Title, Description, Status, Priority, CreatedAt, PlannedDate, ClosedAt,
                   CreatedByUserId, AssignedToUserId, ResultComment, ImagePath, IsArchived)
                  VALUES
                  (@requestNumber, @energyObjectId, @requestType, @title, @description, @status, @priority, @createdAt, @plannedDate, @closedAt,
                   @createdByUserId, @assignedToUserId, @resultComment, NULL, 0);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                connection,
                transaction))
            {
                command.Parameters.AddWithValue("@requestNumber", requestNumber);
                command.Parameters.AddWithValue("@energyObjectId", energyObjectId);
                command.Parameters.AddWithValue("@requestType", requestType);
                command.Parameters.AddWithValue("@title", title);
                command.Parameters.AddWithValue("@description", description);
                command.Parameters.AddWithValue("@status", status);
                command.Parameters.AddWithValue("@priority", priority);
                command.Parameters.AddWithValue("@createdAt", createdAt);
                command.Parameters.AddWithValue("@plannedDate", plannedDate);
                command.Parameters.AddWithValue("@closedAt", status == Catalogs.RequestStatusCompleted ? (object)DateTime.Now.AddDays(-1) : DBNull.Value);
                command.Parameters.AddWithValue("@createdByUserId", createdByUserId);
                command.Parameters.AddWithValue("@assignedToUserId", assignedToUserId);
                command.Parameters.AddWithValue("@resultComment", string.IsNullOrWhiteSpace(resultComment) ? (object)DBNull.Value : resultComment);
                return (int)command.ExecuteScalar();
            }
        }

        private static void InsertWorkLog(SqlConnection connection, SqlTransaction transaction, int requestId, int userId, string actionType, string commentText, DateTime createdAt, bool isFinal)
        {
            using (var command = new SqlCommand(
                @"INSERT INTO WorkLogs (RequestId, UserId, ActionType, CommentText, CreatedAt, ImagePath, IsFinal)
                  VALUES (@requestId, @userId, @actionType, @commentText, @createdAt, NULL, @isFinal)",
                connection,
                transaction))
            {
                command.Parameters.AddWithValue("@requestId", requestId);
                command.Parameters.AddWithValue("@userId", userId);
                command.Parameters.AddWithValue("@actionType", actionType);
                command.Parameters.AddWithValue("@commentText", commentText);
                command.Parameters.AddWithValue("@createdAt", createdAt);
                command.Parameters.AddWithValue("@isFinal", isFinal);
                command.ExecuteNonQuery();
            }
        }

        private static string EscapeDatabaseName(string databaseName)
        {
            return databaseName.Replace("]", "]]");
        }

        private static string BuildCreatedDatabaseMessage()
        {
            return "База данных успешно создана и заполнена тестовыми данными.\n\n" +
                   "Доступные учетные записи:\n" +
                   "1. admin / demo123 — администратор\n" +
                   "2. dispatcher / demo123 — диспетчер\n" +
                   "3. technician1 / demo123 — исполнитель\n" +
                   "4. technician2 / demo123 — исполнитель";
        }
    }
}
