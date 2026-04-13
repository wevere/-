using System;
using System.Data.SqlClient;
using Nastiks.Data;
using Nastiks.Helpers;
using Nastiks.Models;
using Nastiks.Reports;

namespace Nastiks.Services
{
    public sealed class ReportService : DbServiceBase
    {
        public ReportService(SqlConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        public ReportDocument Generate(string reportKind, DateTime startDate, DateTime endDate, UserModel currentUser)
        {
            return Execute(connection =>
            {
                if (reportKind == Catalogs.ReportKinds[0])
                {
                    return BuildRequestsForPeriod(connection, startDate, endDate, currentUser);
                }

                if (reportKind == Catalogs.ReportKinds[1])
                {
                    return BuildOverdueRequests(connection, startDate, endDate, currentUser);
                }

                if (reportKind == Catalogs.ReportKinds[2])
                {
                    return BuildStatusDistribution(connection, startDate, endDate, currentUser);
                }

                return BuildExecutorRating(connection, startDate, endDate, currentUser);
            });
        }

        private static ReportDocument BuildRequestsForPeriod(SqlConnection connection, DateTime startDate, DateTime endDate, UserModel currentUser)
        {
            var report = CreateBaseReport("Оперативный отчет по заявкам", Catalogs.ReportKinds[0], startDate, endDate);
            report.Columns.Add("Номер");
            report.Columns.Add("Заголовок");
            report.Columns.Add("Статус");
            report.Columns.Add("Исполнитель");
            report.Columns.Add("План");

            var filter = currentUser.Role == Catalogs.RoleTechnician ? " AND r.AssignedToUserId = @userId" : string.Empty;
            using (var command = new SqlCommand(
                @"SELECT r.RequestNumber, r.Title, r.Status, ISNULL(u.FullName, N'Не назначен') AS AssignedToName, r.PlannedDate
                  FROM Requests r
                  LEFT JOIN Users u ON u.Id = r.AssignedToUserId
                  WHERE r.CreatedAt >= @startDate AND r.CreatedAt < @endDate" + filter + @"
                  ORDER BY r.CreatedAt DESC",
                connection))
            {
                command.Parameters.AddWithValue("@startDate", startDate.Date);
                command.Parameters.AddWithValue("@endDate", endDate.Date.AddDays(1));
                if (currentUser.Role == Catalogs.RoleTechnician)
                {
                    command.Parameters.AddWithValue("@userId", currentUser.Id);
                }

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        report.Rows.Add(new[]
                        {
                            reader.GetStringSafe("RequestNumber"),
                            reader.GetStringSafe("Title"),
                            reader.GetStringSafe("Status"),
                            reader.GetStringSafe("AssignedToName"),
                            reader.GetNullableDateTime("PlannedDate").HasValue
                                ? reader.GetNullableDateTime("PlannedDate").Value.ToString("dd.MM.yyyy")
                                : "-"
                        });
                    }
                }
            }

            report.SummaryLines.Add("Всего заявок: " + report.Rows.Count);
            return report;
        }

        private static ReportDocument BuildOverdueRequests(SqlConnection connection, DateTime startDate, DateTime endDate, UserModel currentUser)
        {
            var report = CreateBaseReport("Оперативный отчет по просроченным заявкам", Catalogs.ReportKinds[1], startDate, endDate);
            report.Columns.Add("Номер");
            report.Columns.Add("Объект");
            report.Columns.Add("Исполнитель");
            report.Columns.Add("Плановая дата");
            report.Columns.Add("Статус");

            var filter = currentUser.Role == Catalogs.RoleTechnician ? " AND r.AssignedToUserId = @userId" : string.Empty;
            using (var command = new SqlCommand(
                @"SELECT r.RequestNumber, eo.ObjectName, ISNULL(u.FullName, N'Не назначен') AS AssignedToName, r.PlannedDate, r.Status
                  FROM Requests r
                  INNER JOIN EnergyObjects eo ON eo.Id = r.EnergyObjectId
                  LEFT JOIN Users u ON u.Id = r.AssignedToUserId
                  WHERE r.CreatedAt >= @startDate AND r.CreatedAt < @endDate
                    AND r.PlannedDate < CAST(GETDATE() AS DATE)
                    AND r.Status NOT IN (N'" + Catalogs.RequestStatusCompleted + "', N'" + Catalogs.RequestStatusRejected + "')" + filter + @"
                  ORDER BY r.PlannedDate",
                connection))
            {
                command.Parameters.AddWithValue("@startDate", startDate.Date);
                command.Parameters.AddWithValue("@endDate", endDate.Date.AddDays(1));
                if (currentUser.Role == Catalogs.RoleTechnician)
                {
                    command.Parameters.AddWithValue("@userId", currentUser.Id);
                }

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        report.Rows.Add(new[]
                        {
                            reader.GetStringSafe("RequestNumber"),
                            reader.GetStringSafe("ObjectName"),
                            reader.GetStringSafe("AssignedToName"),
                            reader.GetNullableDateTime("PlannedDate").HasValue
                                ? reader.GetNullableDateTime("PlannedDate").Value.ToString("dd.MM.yyyy")
                                : "-",
                            reader.GetStringSafe("Status")
                        });
                    }
                }
            }

            report.SummaryLines.Add("Просроченных заявок: " + report.Rows.Count);
            return report;
        }

        private static ReportDocument BuildStatusDistribution(SqlConnection connection, DateTime startDate, DateTime endDate, UserModel currentUser)
        {
            var report = CreateBaseReport("Аналитический отчет по статусам", Catalogs.ReportKinds[2], startDate, endDate);
            report.Columns.Add("Статус");
            report.Columns.Add("Количество");
            report.Columns.Add("Доля, %");

            var filter = currentUser.Role == Catalogs.RoleTechnician ? " AND AssignedToUserId = @userId" : string.Empty;
            var total = 0;

            using (var totalCommand = new SqlCommand(
                @"SELECT COUNT(*) FROM Requests
                  WHERE CreatedAt >= @startDate AND CreatedAt < @endDate" + filter,
                connection))
            {
                totalCommand.Parameters.AddWithValue("@startDate", startDate.Date);
                totalCommand.Parameters.AddWithValue("@endDate", endDate.Date.AddDays(1));
                if (currentUser.Role == Catalogs.RoleTechnician)
                {
                    totalCommand.Parameters.AddWithValue("@userId", currentUser.Id);
                }

                total = (int)totalCommand.ExecuteScalar();
            }

            using (var command = new SqlCommand(
                @"SELECT Status, COUNT(*) AS ItemCount
                  FROM Requests
                  WHERE CreatedAt >= @startDate AND CreatedAt < @endDate" + filter + @"
                  GROUP BY Status
                  ORDER BY ItemCount DESC",
                connection))
            {
                command.Parameters.AddWithValue("@startDate", startDate.Date);
                command.Parameters.AddWithValue("@endDate", endDate.Date.AddDays(1));
                if (currentUser.Role == Catalogs.RoleTechnician)
                {
                    command.Parameters.AddWithValue("@userId", currentUser.Id);
                }

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var count = reader.GetInt32Safe("ItemCount");
                        var percent = total == 0 ? 0 : (count * 100.0 / total);
                        report.Rows.Add(new[]
                        {
                            reader.GetStringSafe("Status"),
                            count.ToString(),
                            percent.ToString("F1")
                        });
                    }
                }
            }

            report.SummaryLines.Add("Всего заявок в выборке: " + total);
            return report;
        }

        private static ReportDocument BuildExecutorRating(SqlConnection connection, DateTime startDate, DateTime endDate, UserModel currentUser)
        {
            var report = CreateBaseReport("Аналитический рейтинг исполнителей", Catalogs.ReportKinds[3], startDate, endDate);
            report.Columns.Add("Исполнитель");
            report.Columns.Add("Всего заявок");
            report.Columns.Add("Выполнено");
            report.Columns.Add("Среднее время, ч");

            var filter = currentUser.Role == Catalogs.RoleTechnician ? " AND u.Id = @userId" : string.Empty;
            using (var command = new SqlCommand(
                @"SELECT u.FullName,
                         COUNT(r.Id) AS TotalCount,
                         SUM(CASE WHEN r.Status = N'" + Catalogs.RequestStatusCompleted + @"' THEN 1 ELSE 0 END) AS CompletedCount,
                         AVG(CASE WHEN r.ClosedAt IS NOT NULL THEN DATEDIFF(HOUR, r.CreatedAt, r.ClosedAt) END) AS AvgHours
                  FROM Users u
                  LEFT JOIN Requests r ON r.AssignedToUserId = u.Id
                    AND r.CreatedAt >= @startDate AND r.CreatedAt < @endDate
                  WHERE u.Role IN (N'" + Catalogs.RoleDispatcher + "', N'" + Catalogs.RoleTechnician + "') AND u.IsActive = 1" + filter + @"
                  GROUP BY u.FullName
                  ORDER BY CompletedCount DESC, TotalCount DESC",
                connection))
            {
                command.Parameters.AddWithValue("@startDate", startDate.Date);
                command.Parameters.AddWithValue("@endDate", endDate.Date.AddDays(1));
                if (currentUser.Role == Catalogs.RoleTechnician)
                {
                    command.Parameters.AddWithValue("@userId", currentUser.Id);
                }

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        report.Rows.Add(new[]
                        {
                            reader.GetStringSafe("FullName"),
                            reader.GetInt32Safe("TotalCount").ToString(),
                            reader.GetInt32Safe("CompletedCount").ToString(),
                            reader["AvgHours"] == DBNull.Value ? "-" : System.Convert.ToDecimal(reader["AvgHours"]).ToString("F1")
                        });
                    }
                }
            }

            report.SummaryLines.Add("Период анализа: " + report.PeriodText);
            return report;
        }

        private static ReportDocument CreateBaseReport(string title, string kind, DateTime startDate, DateTime endDate)
        {
            return new ReportDocument
            {
                Title = title,
                ReportKind = kind,
                PeriodText = string.Format("{0:dd.MM.yyyy} - {1:dd.MM.yyyy}", startDate, endDate)
            };
        }
    }
}
