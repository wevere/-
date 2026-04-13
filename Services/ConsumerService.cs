using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Nastiks.Data;
using Nastiks.Models;

namespace Nastiks.Services
{
    public sealed class ConsumerService : DbServiceBase
    {
        public ConsumerService(SqlConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        public IList<ConsumerModel> GetAll()
        {
            return Execute(connection =>
            {
                var items = new List<ConsumerModel>();
                using (var command = new SqlCommand(
                    @"SELECT Id, ConsumerType, FullNameOrCompany, ContactPerson, Phone, Email, Address, ImagePath, IsActive
                      FROM Consumers
                      ORDER BY FullNameOrCompany",
                    connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new ConsumerModel
                        {
                            Id = reader.GetInt32Safe("Id"),
                            ConsumerType = reader.GetStringSafe("ConsumerType"),
                            FullNameOrCompany = reader.GetStringSafe("FullNameOrCompany"),
                            ContactPerson = reader.GetStringSafe("ContactPerson"),
                            Phone = reader.GetStringSafe("Phone"),
                            Email = reader.GetStringSafe("Email"),
                            Address = reader.GetStringSafe("Address"),
                            ImagePath = reader.GetStringSafe("ImagePath"),
                            IsActive = reader.GetBooleanSafe("IsActive")
                        });
                    }
                }

                return items;
            });
        }

        public void Save(ConsumerModel consumer)
        {
            Execute(connection =>
            {
                if (consumer.Id == 0)
                {
                    using (var command = new SqlCommand(
                        @"INSERT INTO Consumers (ConsumerType, FullNameOrCompany, ContactPerson, Phone, Email, Address, ImagePath, IsActive)
                          VALUES (@consumerType, @name, @contactPerson, @phone, @email, @address, @imagePath, @isActive)",
                        connection))
                    {
                        FillParameters(command, consumer);
                        command.ExecuteNonQuery();
                    }
                }
                else
                {
                    using (var command = new SqlCommand(
                        @"UPDATE Consumers
                          SET ConsumerType = @consumerType,
                              FullNameOrCompany = @name,
                              ContactPerson = @contactPerson,
                              Phone = @phone,
                              Email = @email,
                              Address = @address,
                              ImagePath = @imagePath,
                              IsActive = @isActive
                          WHERE Id = @id",
                        connection))
                    {
                        command.Parameters.AddWithValue("@id", consumer.Id);
                        FillParameters(command, consumer);
                        command.ExecuteNonQuery();
                    }
                }
            });
        }

        public void SetActive(int id, bool isActive)
        {
            Execute(connection =>
            {
                using (var command = new SqlCommand("UPDATE Consumers SET IsActive = @isActive WHERE Id = @id", connection))
                {
                    command.Parameters.AddWithValue("@id", id);
                    command.Parameters.AddWithValue("@isActive", isActive);
                    command.ExecuteNonQuery();
                }
            });
        }

        private static void FillParameters(SqlCommand command, ConsumerModel consumer)
        {
            command.Parameters.AddWithValue("@consumerType", consumer.ConsumerType);
            command.Parameters.AddWithValue("@name", consumer.FullNameOrCompany);
            command.Parameters.AddWithValue("@contactPerson", string.IsNullOrWhiteSpace(consumer.ContactPerson) ? (object)DBNull.Value : consumer.ContactPerson);
            command.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(consumer.Phone) ? (object)DBNull.Value : consumer.Phone);
            command.Parameters.AddWithValue("@email", string.IsNullOrWhiteSpace(consumer.Email) ? (object)DBNull.Value : consumer.Email);
            command.Parameters.AddWithValue("@address", string.IsNullOrWhiteSpace(consumer.Address) ? (object)DBNull.Value : consumer.Address);
            command.Parameters.AddWithValue("@imagePath", string.IsNullOrWhiteSpace(consumer.ImagePath) ? (object)DBNull.Value : consumer.ImagePath);
            command.Parameters.AddWithValue("@isActive", consumer.IsActive);
        }
    }
}
