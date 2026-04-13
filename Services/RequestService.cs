using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Nastiks.Data;
using Nastiks.Helpers;
using Nastiks.Models;

namespace Nastiks.Services
{
    public sealed class RequestService : DbServiceBase
    {
        public RequestService(SqlConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        public IList<RequestListItemModel> GetRequests(UserModel currentUser)
        {
            return Execute(connection =>
            {
                var items = new List<RequestListItemModel>();
                var filterByExecutor = currentUser != null && currentUser.Role == Catalogs.RoleTechnician;

                var sql =
                    @"SELECT r.Id, r.RequestNumber, c.FullNameOrCompany AS ConsumerName, eo.ObjectName AS EnergyObjectName,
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
            });
        }

        public RequestModel GetById(int requestId)
        {
            return Execute(connection =>
            {
                using (var command = new SqlCommand(
                    @"SELECT r.Id, r.RequestNumber, r.EnergyObjectId, eo.ObjectName AS EnergyObjectName,
                             c.FullNameOrCompany AS ConsumerName, r.RequestType, r.Title, r.Description, r.Status,
                             r.Priority, r.CreatedAt, r.PlannedDate, r.ClosedAt, r.CreatedByUserId,
                             cu.FullName AS CreatedByName, r.AssignedToUserId, au.FullName AS AssignedToName,
                             r.ResultComment, r.ImagePath, r.IsArchived
                      FROM Requests r
                      INNER JOIN EnergyObjects eo ON eo.Id = r.EnergyObjectId
                      INNER JOIN Consumers c ON c.Id = eo.ConsumerId
                      INNER JOIN Users cu ON cu.Id = r.CreatedByUserId
                      LEFT JOIN Users au ON au.Id = r.AssignedToUserId
                      WHERE r.Id = @id",
                    connection))
                {
                    command.Parameters.AddWithValue("@id", requestId);
                    using (var reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            return null;
                        }

                        return new RequestModel
                        {
                            Id = reader.GetInt32Safe("Id"),
                            RequestNumber = reader.GetStringSafe("RequestNumber"),
                            EnergyObjectId = reader.GetInt32Safe("EnergyObjectId"),
                            EnergyObjectName = reader.GetStringSafe("EnergyObjectName"),
                            ConsumerName = reader.GetStringSafe("ConsumerName"),
                            RequestType = reader.GetStringSafe("RequestType"),
                            Title = reader.GetStringSafe("Title"),
                            Description = reader.GetStringSafe("Description"),
                            Status = reader.GetStringSafe("Status"),
                            Priority = reader.GetStringSafe("Priority"),
                            CreatedAt = reader.GetDateTimeSafe("CreatedAt"),
                            PlannedDate = reader.GetNullableDateTime("PlannedDate"),
                            ClosedAt = reader.GetNullableDateTime("ClosedAt"),
                            CreatedByUserId = reader.GetInt32Safe("CreatedByUserId"),
                            CreatedByName = reader.GetStringSafe("CreatedByName"),
                            AssignedToUserId = reader.GetNullableInt32("AssignedToUserId"),
                            AssignedToName = reader.GetStringSafe("AssignedToName"),
                            ResultComment = reader.GetStringSafe("ResultComment"),
                            ImagePath = reader.GetStringSafe("ImagePath"),
                            IsArchived = reader.GetBooleanSafe("IsArchived")
                        };
                    }
                }
            });
        }

        public string GenerateRequestNumber()
        {
            return Execute(connection =>
            {
                using (var command = new SqlCommand("SELECT ISNULL(MAX(Id), 0) + 1 FROM Requests", connection))
                {
                    var nextId = (int)command.ExecuteScalar();
                    return string.Format("REQ-{0:yyyyMMdd}-{1:0000}", DateTime.Now, nextId);
                }
            });
        }

        public void Save(RequestModel request, UserModel currentUser)
        {
            Execute(connection =>
            {
                if (request.Id == 0)
                {
                    request.RequestNumber = GenerateRequestNumber();
                    using (var command = new SqlCommand(
                        @"INSERT INTO Requests
                          (RequestNumber, EnergyObjectId, RequestType, Title, Description, Status, Priority, CreatedAt, PlannedDate, ClosedAt,
                           CreatedByUserId, AssignedToUserId, ResultComment, ImagePath, IsArchived)
                          VALUES
                          (@requestNumber, @energyObjectId, @requestType, @title, @description, @status, @priority, GETDATE(), @plannedDate, @closedAt,
                           @createdByUserId, @assignedToUserId, @resultComment, @imagePath, @isArchived);
                          SELECT CAST(SCOPE_IDENTITY() AS INT);",
                        connection))
                    {
                        FillParameters(command, request, currentUser, true);
                        request.Id = (int)command.ExecuteScalar();
                    }

                    return;
                }

                var currentState = GetCurrentState(connection, request.Id);
                var isAssignedExecutor = currentUser.Role == Catalogs.RoleTechnician && currentState.AssignedToUserId == currentUser.Id;
                if (!RequestWorkflowHelper.IsTransitionAllowed(currentState.Status, request.Status, currentUser.Role, isAssignedExecutor))
                {
                    throw new InvalidOperationException("Выбранный переход статуса недоступен для текущего пользователя.");
                }

                if (currentUser.Role == Catalogs.RoleTechnician && !isAssignedExecutor)
                {
                    throw new InvalidOperationException("Исполнитель может работать только со своими назначенными заявками.");
                }

                if (currentUser.Role == Catalogs.RoleTechnician)
                {
                    using (var command = new SqlCommand(
                        @"UPDATE Requests
                          SET Status = @status,
                              PlannedDate = @plannedDate,
                              ClosedAt = @closedAt,
                              ResultComment = @resultComment,
                              ImagePath = @imagePath
                          WHERE Id = @id",
                        connection))
                    {
                        command.Parameters.AddWithValue("@id", request.Id);
                        command.Parameters.AddWithValue("@status", request.Status);
                        command.Parameters.AddWithValue("@plannedDate", request.PlannedDate.HasValue ? (object)request.PlannedDate.Value : DBNull.Value);
                        command.Parameters.AddWithValue("@closedAt", GetClosedAtValue(request.Status));
                        command.Parameters.AddWithValue("@resultComment", string.IsNullOrWhiteSpace(request.ResultComment) ? (object)DBNull.Value : request.ResultComment);
                        command.Parameters.AddWithValue("@imagePath", string.IsNullOrWhiteSpace(request.ImagePath) ? (object)DBNull.Value : request.ImagePath);
                        command.ExecuteNonQuery();
                    }

                    return;
                }

                using (var command = new SqlCommand(
                    @"UPDATE Requests
                      SET EnergyObjectId = @energyObjectId,
                          RequestType = @requestType,
                          Title = @title,
                          Description = @description,
                          Status = @status,
                          Priority = @priority,
                          PlannedDate = @plannedDate,
                          ClosedAt = @closedAt,
                          AssignedToUserId = @assignedToUserId,
                          ResultComment = @resultComment,
                          ImagePath = @imagePath,
                          IsArchived = @isArchived
                      WHERE Id = @id",
                    connection))
                {
                    command.Parameters.AddWithValue("@id", request.Id);
                    FillParameters(command, request, currentUser, false);
                    command.ExecuteNonQuery();
                }
            });
        }

        public void Archive(int requestId)
        {
            Execute(connection =>
            {
                using (var command = new SqlCommand("UPDATE Requests SET IsArchived = 1 WHERE Id = @id", connection))
                {
                    command.Parameters.AddWithValue("@id", requestId);
                    command.ExecuteNonQuery();
                }
            });
        }

        private static void FillParameters(SqlCommand command, RequestModel request, UserModel currentUser, bool isNew)
        {
            if (isNew)
            {
                command.Parameters.AddWithValue("@requestNumber", request.RequestNumber);
                command.Parameters.AddWithValue("@createdByUserId", currentUser.Id);
            }

            command.Parameters.AddWithValue("@energyObjectId", request.EnergyObjectId);
            command.Parameters.AddWithValue("@requestType", request.RequestType);
            command.Parameters.AddWithValue("@title", request.Title);
            command.Parameters.AddWithValue("@description", string.IsNullOrWhiteSpace(request.Description) ? (object)DBNull.Value : request.Description);
            command.Parameters.AddWithValue("@status", string.IsNullOrWhiteSpace(request.Status) ? Catalogs.RequestStatusNew : request.Status);
            command.Parameters.AddWithValue("@priority", request.Priority);
            command.Parameters.AddWithValue("@plannedDate", request.PlannedDate.HasValue ? (object)request.PlannedDate.Value : DBNull.Value);
            command.Parameters.AddWithValue("@closedAt", GetClosedAtValue(request.Status));
            command.Parameters.AddWithValue("@assignedToUserId", request.AssignedToUserId.HasValue ? (object)request.AssignedToUserId.Value : DBNull.Value);
            command.Parameters.AddWithValue("@resultComment", string.IsNullOrWhiteSpace(request.ResultComment) ? (object)DBNull.Value : request.ResultComment);
            command.Parameters.AddWithValue("@imagePath", string.IsNullOrWhiteSpace(request.ImagePath) ? (object)DBNull.Value : request.ImagePath);
            command.Parameters.AddWithValue("@isArchived", request.IsArchived);
        }

        private static RequestModel GetCurrentState(SqlConnection connection, int requestId)
        {
            using (var command = new SqlCommand("SELECT Id, Status, AssignedToUserId FROM Requests WHERE Id = @id", connection))
            {
                command.Parameters.AddWithValue("@id", requestId);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        throw new InvalidOperationException("Заявка не найдена.");
                    }

                    return new RequestModel
                    {
                        Id = reader.GetInt32Safe("Id"),
                        Status = reader.GetStringSafe("Status"),
                        AssignedToUserId = reader.GetNullableInt32("AssignedToUserId")
                    };
                }
            }
        }

        private static object GetClosedAtValue(string status)
        {
            return status == Catalogs.RequestStatusCompleted || status == Catalogs.RequestStatusRejected
                ? (object)DateTime.Now
                : DBNull.Value;
        }
    }
}
