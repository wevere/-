using System.Data.SqlClient;
using Nastiks.Data;
using Nastiks.Helpers;
using Nastiks.Models;

namespace Nastiks.Services
{
    public sealed class AuthService : DbServiceBase
    {
        public AuthService(SqlConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        public UserModel Authenticate(string login, string password)
        {
            return Execute(connection =>
            {
                using (var command = new SqlCommand(
                    @"SELECT TOP 1 Id, FullName, Login, PasswordHash, Role, Phone, IsActive, CreatedAt
                      FROM Users
                      WHERE Login = @login",
                    connection))
                {
                    command.Parameters.AddWithValue("@login", login);

                    using (var reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            return null;
                        }

                        var user = new UserModel
                        {
                            Id = reader.GetInt32Safe("Id"),
                            FullName = reader.GetStringSafe("FullName"),
                            Login = reader.GetStringSafe("Login"),
                            PasswordHash = reader.GetStringSafe("PasswordHash"),
                            Role = reader.GetStringSafe("Role"),
                            Phone = reader.GetStringSafe("Phone"),
                            IsActive = reader.GetBooleanSafe("IsActive"),
                            CreatedAt = reader.GetDateTimeSafe("CreatedAt")
                        };

                        if (!user.IsActive)
                        {
                            return user;
                        }

                        return PasswordHasher.Verify(password, user.PasswordHash) ? user : null;
                    }
                }
            });
        }
    }
}
