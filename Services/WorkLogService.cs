using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Nastiks.Data;
using Nastiks.Models;

namespace Nastiks.Services
{
    public sealed class WorkLogService : DbServiceBase
    {
        public WorkLogService(SqlConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        public IList<WorkLogModel> GetAll()
        {
            return Execute(connection =>
            {
                var items = new List<WorkLogModel>();
                using (var command = new SqlCommand(
                    @"SELECT wl.Id, wl.RequestId, wl.UserId, wl.ActionType, wl.CommentText, wl.CreatedAt, wl.ImagePath, wl.IsFinal,
                             u.FullName AS UserFullName, r.RequestNumber
                      FROM WorkLogs wl
                      INNER JOIN Users u ON u.Id = wl.UserId
                      INNER JOIN Requests r ON r.Id = wl.RequestId
                      ORDER BY wl.CreatedAt DESC",
                    connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new WorkLogModel
                        {
                            Id = reader.GetInt32Safe("Id"),
                            RequestId = reader.GetInt32Safe("RequestId"),
                            UserId = reader.GetInt32Safe("UserId"),
                            ActionType = reader.GetStringSafe("ActionType"),
                            CommentText = reader.GetStringSafe("CommentText"),
                            CreatedAt = reader.GetDateTimeSafe("CreatedAt"),
                            ImagePath = reader.GetStringSafe("ImagePath"),
                            IsFinal = reader.GetBooleanSafe("IsFinal"),
                            UserFullName = reader.GetStringSafe("UserFullName"),
                            RequestNumber = reader.GetStringSafe("RequestNumber")
                        });
                    }
                }

                return items;
            });
        }

        public IList<WorkLogModel> GetByRequest(int requestId)
        {
            return Execute(connection =>
            {
                var items = new List<WorkLogModel>();
                using (var command = new SqlCommand(
                    @"SELECT wl.Id, wl.RequestId, wl.UserId, wl.ActionType, wl.CommentText, wl.CreatedAt, wl.ImagePath, wl.IsFinal,
                             u.FullName AS UserFullName
                      FROM WorkLogs wl
                      INNER JOIN Users u ON u.Id = wl.UserId
                      WHERE wl.RequestId = @requestId
                      ORDER BY wl.CreatedAt DESC",
                    connection))
                {
                    command.Parameters.AddWithValue("@requestId", requestId);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new WorkLogModel
                            {
                                Id = reader.GetInt32Safe("Id"),
                                RequestId = reader.GetInt32Safe("RequestId"),
                                UserId = reader.GetInt32Safe("UserId"),
                                ActionType = reader.GetStringSafe("ActionType"),
                                CommentText = reader.GetStringSafe("CommentText"),
                                CreatedAt = reader.GetDateTimeSafe("CreatedAt"),
                                ImagePath = reader.GetStringSafe("ImagePath"),
                                IsFinal = reader.GetBooleanSafe("IsFinal"),
                                UserFullName = reader.GetStringSafe("UserFullName")
                            });
                        }
                    }
                }

                return items;
            });
        }

        public void Add(WorkLogModel workLog)
        {
            Execute(connection =>
            {
                using (var command = new SqlCommand(
                    @"INSERT INTO WorkLogs (RequestId, UserId, ActionType, CommentText, CreatedAt, ImagePath, IsFinal)
                      VALUES (@requestId, @userId, @actionType, @commentText, GETDATE(), @imagePath, @isFinal)",
                    connection))
                {
                    command.Parameters.AddWithValue("@requestId", workLog.RequestId);
                    command.Parameters.AddWithValue("@userId", workLog.UserId);
                    command.Parameters.AddWithValue("@actionType", workLog.ActionType);
                    command.Parameters.AddWithValue("@commentText", string.IsNullOrWhiteSpace(workLog.CommentText) ? (object)DBNull.Value : workLog.CommentText);
                    command.Parameters.AddWithValue("@imagePath", string.IsNullOrWhiteSpace(workLog.ImagePath) ? (object)DBNull.Value : workLog.ImagePath);
                    command.Parameters.AddWithValue("@isFinal", workLog.IsFinal);
                    command.ExecuteNonQuery();
                }
            });
        }
    }
}
