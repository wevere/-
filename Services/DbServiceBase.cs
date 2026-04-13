using System;
using System.Data.SqlClient;
using Nastiks.Data;

namespace Nastiks.Services
{
    public abstract class DbServiceBase
    {
        private readonly SqlConnectionFactory _connectionFactory;

        protected DbServiceBase(SqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        protected T Execute<T>(Func<SqlConnection, T> action)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                return action(connection);
            }
        }

        protected void Execute(Action<SqlConnection> action)
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                connection.Open();
                action(connection);
            }
        }
    }
}
