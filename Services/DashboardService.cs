using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using Nastiks.Data;
using Nastiks.Helpers;
using Nastiks.Models;

namespace Nastiks.Services
{
    public sealed class DashboardService : DbServiceBase
    {
        public DashboardService(SqlConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        public DashboardMetricsModel GetMetrics(UserModel currentUser)
        {
            return Execute(connection =>
            {
                var metrics = new DashboardMetricsModel();
                var filterByExecutor = currentUser != null && currentUser.Role == Catalogs.RoleTechnician;
                var requestWhereClause = filterByExecutor
                    ? " WHERE IsArchived = 0 AND AssignedToUserId = @userId "
                    : " WHERE IsArchived = 0 ";

                metrics.TotalRequests = ExecuteCount(connection, "SELECT COUNT(*) FROM Requests" + requestWhereClause, filterByExecutor ? currentUser.Id : (int?)null);
                metrics.NewRequests = ExecuteCount(connection, "SELECT COUNT(*) FROM Requests" + requestWhereClause + " AND Status = N'" + Catalogs.RequestStatusNew + "'", filterByExecutor ? currentUser.Id : (int?)null);
                metrics.InProgressRequests = ExecuteCount(connection, "SELECT COUNT(*) FROM Requests" + requestWhereClause + " AND Status IN (N'" + Catalogs.RequestStatusAccepted + "', N'" + Catalogs.RequestStatusInProgress + "', N'" + Catalogs.RequestStatusWaiting + "')", filterByExecutor ? currentUser.Id : (int?)null);
                metrics.CompletedRequests = ExecuteCount(connection, "SELECT COUNT(*) FROM Requests" + requestWhereClause + " AND Status = N'" + Catalogs.RequestStatusCompleted + "'", filterByExecutor ? currentUser.Id : (int?)null);
                metrics.OverdueRequests = ExecuteCount(connection, "SELECT COUNT(*) FROM Requests" + requestWhereClause + " AND PlannedDate < CAST(GETDATE() AS DATE) AND Status NOT IN (N'" + Catalogs.RequestStatusCompleted + "', N'" + Catalogs.RequestStatusRejected + "')", filterByExecutor ? currentUser.Id : (int?)null);
                metrics.RequestsByStatus = GetGroupedCounts(connection, currentUser, "r.Status", Catalogs.RequestStatuses);
                metrics.RequestsByPriority = GetGroupedCounts(connection, currentUser, "r.Priority", Catalogs.RequestPriorities);
                metrics.RequestsByType = GetGroupedCounts(connection, currentUser, "r.RequestType", Catalogs.RequestTypes);
                metrics.RecentRequests = GetRecentRequests(connection, currentUser);

                return metrics;
            });
        }

        private static int ExecuteCount(SqlConnection connection, string sql, int? userId)
        {
            using (var command = new SqlCommand(sql, connection))
            {
                if (userId.HasValue)
                {
                    command.Parameters.AddWithValue("@userId", userId.Value);
                }

                return (int)command.ExecuteScalar();
            }
        }

        private static IList<AggregateValueModel> GetGroupedCounts(SqlConnection connection, UserModel currentUser, string groupColumnSql, IEnumerable<string> orderedLabels)
        {
            var filterByExecutor = currentUser != null && currentUser.Role == Catalogs.RoleTechnician;
            var sql =
                "SELECT " + groupColumnSql + " AS BucketName, COUNT(*) AS TotalCount" +
                " FROM Requests r" +
                " WHERE r.IsArchived = 0";

            if (filterByExecutor)
            {
                sql += " AND r.AssignedToUserId = @userId";
            }

            sql += " GROUP BY " + groupColumnSql;

            var lookup = new Dictionary<string, int>();
            using (var command = new SqlCommand(sql, connection))
            {
                if (filterByExecutor)
                {
                    command.Parameters.AddWithValue("@userId", currentUser.Id);
                }

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var label = reader.GetStringSafe("BucketName");
                        lookup[label] = reader.GetInt32Safe("TotalCount");
                    }
                }
            }

            var orderedItems = orderedLabels
                .Select(label => new AggregateValueModel
                {
                    Label = label,
                    Value = lookup.ContainsKey(label) ? lookup[label] : 0
                })
                .ToList();

            foreach (var extraItem in lookup
                .Where(item => orderedItems.All(existing => existing.Label != item.Key))
                .OrderBy(item => item.Key))
            {
                orderedItems.Add(new AggregateValueModel
                {
                    Label = extraItem.Key,
                    Value = extraItem.Value
                });
            }

            return orderedItems;
        }

        private static IList<RequestListItemModel> GetRecentRequests(SqlConnection connection, UserModel currentUser)
        {
            var items = new List<RequestListItemModel>();
            var filterByExecutor = currentUser != null && currentUser.Role == Catalogs.RoleTechnician;
            var sql =
                @"SELECT TOP 10 r.Id, r.RequestNumber, c.FullNameOrCompany AS ConsumerName, eo.ObjectName AS EnergyObjectName,
                         r.RequestType, r.Title, r.Status, r.Priority, r.CreatedAt, r.PlannedDate, r.ClosedAt,
                         ISNULL(au.FullName, N'Не назначен') AS AssignedToName, r.ResultComment, r.ImagePath, r.IsArchived
                  FROM Requests r
                  INNER JOIN EnergyObjects eo ON eo.Id = r.EnergyObjectId
                  INNER JOIN Consumers c ON c.Id = eo.ConsumerId
                  LEFT JOIN Users au ON au.Id = r.AssignedToUserId
                  WHERE r.IsArchived = 0";

            if (filterByExecutor)
            {
                sql += " AND r.AssignedToUserId = @userId";
            }

            sql += " ORDER BY r.CreatedAt DESC";

            using (var command = new SqlCommand(sql, connection))
            {
                if (filterByExecutor)
                {
                    command.Parameters.AddWithValue("@userId", currentUser.Id);
                }

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new RequestListItemModel
                        {
                            Id = reader.GetInt32Safe("Id"),
                            RequestNumber = reader.GetStringSafe("RequestNumber"),
                            ConsumerName = reader.GetStringSafe("ConsumerName"),
                            EnergyObjectName = reader.GetStringSafe("EnergyObjectName"),
                            RequestType = reader.GetStringSafe("RequestType"),
                            Title = reader.GetStringSafe("Title"),
                            Status = reader.GetStringSafe("Status"),
                            Priority = reader.GetStringSafe("Priority"),
                            CreatedAt = reader.GetDateTimeSafe("CreatedAt"),
                            PlannedDate = reader.GetNullableDateTime("PlannedDate"),
                            ClosedAt = reader.GetNullableDateTime("ClosedAt"),
                            AssignedToName = reader.GetStringSafe("AssignedToName"),
                            ResultComment = reader.GetStringSafe("ResultComment"),
                            ImagePath = reader.GetStringSafe("ImagePath"),
                            IsArchived = reader.GetBooleanSafe("IsArchived")
                        });
                    }
                }
            }

            return items;
        }
    }
}
