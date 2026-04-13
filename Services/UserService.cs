using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Nastiks.Data;
using Nastiks.Helpers;
using Nastiks.Models;

namespace Nastiks.Services
{
    public sealed class UserService : DbServiceBase
    {
        public UserService(SqlConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        public IList<UserModel> GetAllUsers()
        {
            return Execute(connection =>
            {
                var items = new List<UserModel>();
                using (var command = new SqlCommand(
                    @"SELECT Id, FullName, Login, PasswordHash, Role, Phone, IsActive, CreatedAt
                      FROM Users
                      ORDER BY FullName",
                    connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new UserModel
                        {
                            Id = reader.GetInt32Safe("Id"),
                            FullName = reader.GetStringSafe("FullName"),
                            Login = reader.GetStringSafe("Login"),
                            PasswordHash = reader.GetStringSafe("PasswordHash"),
                            Role = reader.GetStringSafe("Role"),
                            Phone = reader.GetStringSafe("Phone"),
                            IsActive = reader.GetBooleanSafe("IsActive"),
                            CreatedAt = reader.GetDateTimeSafe("CreatedAt")
                        });
                    }
                }

                return items;
            });
        }

        public IList<UserModel> GetActiveExecutors()
        {
            return Execute(connection =>
            {
                var items = new List<UserModel>();
                using (var command = new SqlCommand(
                    @"SELECT Id, FullName, Login, PasswordHash, Role, Phone, IsActive, CreatedAt
                      FROM Users
                      WHERE IsActive = 1 AND Role IN (@role1, @role2)
                      ORDER BY FullName",
                    connection))
                {
                    command.Parameters.AddWithValue("@role1", Catalogs.RoleDispatcher);
                    command.Parameters.AddWithValue("@role2", Catalogs.RoleTechnician);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            items.Add(new UserModel
                            {
                                Id = reader.GetInt32Safe("Id"),
                                FullName = reader.GetStringSafe("FullName"),
                                Login = reader.GetStringSafe("Login"),
                                PasswordHash = reader.GetStringSafe("PasswordHash"),
                                Role = reader.GetStringSafe("Role"),
                                Phone = reader.GetStringSafe("Phone"),
                                IsActive = reader.GetBooleanSafe("IsActive"),
                                CreatedAt = reader.GetDateTimeSafe("CreatedAt")
                            });
                        }
                    }
                }

                return items;
            });
        }

        public bool LoginExists(string login, int? excludeId = null)
        {
            return Execute(connection =>
            {
                using (var command = new SqlCommand(
                    @"SELECT COUNT(*) FROM Users WHERE Login = @login AND (@excludeId IS NULL OR Id <> @excludeId)",
                    connection))
                {
                    command.Parameters.AddWithValue("@login", login);
                    command.Parameters.AddWithValue("@excludeId", excludeId.HasValue ? (object)excludeId.Value : DBNull.Value);
                    return (int)command.ExecuteScalar() > 0;
                }
            });
        }

        public void SaveUser(UserModel user, string plainPassword, bool allowAdministrator)
        {
            if (!allowAdministrator && user.Role == Catalogs.RoleAdministrator)
            {
                throw new InvalidOperationException("Создание администратора доступно только администратору системы.");
            }

            Execute(connection =>
            {
                if (user.Id == 0)
                {
                    using (var command = new SqlCommand(
                        @"INSERT INTO Users (FullName, Login, PasswordHash, Role, Phone, IsActive, CreatedAt)
                          VALUES (@fullName, @login, @passwordHash, @role, @phone, @isActive, GETDATE())",
                        connection))
                    {
                        command.Parameters.AddWithValue("@fullName", user.FullName);
                        command.Parameters.AddWithValue("@login", user.Login);
                        command.Parameters.AddWithValue("@passwordHash", PasswordHasher.Hash(plainPassword));
                        command.Parameters.AddWithValue("@role", user.Role);
                        command.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(user.Phone) ? (object)DBNull.Value : user.Phone);
                        command.Parameters.AddWithValue("@isActive", user.IsActive);
                        command.ExecuteNonQuery();
                    }
                }
                else
                {
                    var sql = string.IsNullOrWhiteSpace(plainPassword)
                        ? @"UPDATE Users
                            SET FullName = @fullName,
                                Login = @login,
                                Role = @role,
                                Phone = @phone,
                                IsActive = @isActive
                            WHERE Id = @id"
                        : @"UPDATE Users
                            SET FullName = @fullName,
                                Login = @login,
                                PasswordHash = @passwordHash,
                                Role = @role,
                                Phone = @phone,
                                IsActive = @isActive
                            WHERE Id = @id";

                    using (var command = new SqlCommand(sql, connection))
                    {
                        command.Parameters.AddWithValue("@id", user.Id);
                        command.Parameters.AddWithValue("@fullName", user.FullName);
                        command.Parameters.AddWithValue("@login", user.Login);
                        command.Parameters.AddWithValue("@role", user.Role);
                        command.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(user.Phone) ? (object)DBNull.Value : user.Phone);
                        command.Parameters.AddWithValue("@isActive", user.IsActive);
                        if (!string.IsNullOrWhiteSpace(plainPassword))
                        {
                            command.Parameters.AddWithValue("@passwordHash", PasswordHasher.Hash(plainPassword));
                        }

                        command.ExecuteNonQuery();
                    }
                }
            });
        }

        public void RegisterUser(UserModel user, string plainPassword)
        {
            SaveUser(user, plainPassword, false);
        }

        public void SetUserActive(int userId, bool isActive)
        {
            Execute(connection =>
            {
                using (var command = new SqlCommand("UPDATE Users SET IsActive = @isActive WHERE Id = @id", connection))
                {
                    command.Parameters.AddWithValue("@id", userId);
                    command.Parameters.AddWithValue("@isActive", isActive);
                    command.ExecuteNonQuery();
                }
            });
        }
    }
}
