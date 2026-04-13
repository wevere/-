using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using Nastiks.Data;
using Nastiks.Models;

namespace Nastiks.Services
{
    public sealed class EnergyObjectService : DbServiceBase
    {
        public EnergyObjectService(SqlConnectionFactory connectionFactory)
            : base(connectionFactory)
        {
        }

        public IList<EnergyObjectModel> GetAll()
        {
            return Execute(connection =>
            {
                var items = new List<EnergyObjectModel>();
                using (var command = new SqlCommand(
                    @"SELECT eo.Id, eo.ConsumerId, c.FullNameOrCompany AS ConsumerName, eo.ObjectName, eo.Address, eo.ObjectType,
                             eo.PowerCapacity, eo.Category, eo.Notes, eo.ImagePath, eo.IsActive
                      FROM EnergyObjects eo
                      INNER JOIN Consumers c ON c.Id = eo.ConsumerId
                      ORDER BY eo.ObjectName",
                    connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        items.Add(new EnergyObjectModel
                        {
                            Id = reader.GetInt32Safe("Id"),
                            ConsumerId = reader.GetInt32Safe("ConsumerId"),
                            ConsumerName = reader.GetStringSafe("ConsumerName"),
                            ObjectName = reader.GetStringSafe("ObjectName"),
                            Address = reader.GetStringSafe("Address"),
                            ObjectType = reader.GetStringSafe("ObjectType"),
                            PowerCapacity = reader.GetDecimalSafe("PowerCapacity"),
                            Category = reader.GetStringSafe("Category"),
                            Notes = reader.GetStringSafe("Notes"),
                            ImagePath = reader.GetStringSafe("ImagePath"),
                            IsActive = reader.GetBooleanSafe("IsActive")
                        });
                    }
                }

                return items;
            });
        }

        public void Save(EnergyObjectModel energyObject)
        {
            Execute(connection =>
            {
                if (energyObject.Id == 0)
                {
                    using (var command = new SqlCommand(
                        @"INSERT INTO EnergyObjects (ConsumerId, ObjectName, Address, ObjectType, PowerCapacity, Category, Notes, ImagePath, IsActive)
                          VALUES (@consumerId, @objectName, @address, @objectType, @powerCapacity, @category, @notes, @imagePath, @isActive)",
                        connection))
                    {
                        FillParameters(command, energyObject);
                        command.ExecuteNonQuery();
                    }
                }
                else
                {
                    using (var command = new SqlCommand(
                        @"UPDATE EnergyObjects
                          SET ConsumerId = @consumerId,
                              ObjectName = @objectName,
                              Address = @address,
                              ObjectType = @objectType,
                              PowerCapacity = @powerCapacity,
                              Category = @category,
                              Notes = @notes,
                              ImagePath = @imagePath,
                              IsActive = @isActive
                          WHERE Id = @id",
                        connection))
                    {
                        command.Parameters.AddWithValue("@id", energyObject.Id);
                        FillParameters(command, energyObject);
                        command.ExecuteNonQuery();
                    }
                }
            });
        }

        public void SetActive(int id, bool isActive)
        {
            Execute(connection =>
            {
                using (var command = new SqlCommand("UPDATE EnergyObjects SET IsActive = @isActive WHERE Id = @id", connection))
                {
                    command.Parameters.AddWithValue("@id", id);
                    command.Parameters.AddWithValue("@isActive", isActive);
                    command.ExecuteNonQuery();
                }
            });
        }

        private static void FillParameters(SqlCommand command, EnergyObjectModel energyObject)
        {
            command.Parameters.AddWithValue("@consumerId", energyObject.ConsumerId);
            command.Parameters.AddWithValue("@objectName", energyObject.ObjectName);
            command.Parameters.AddWithValue("@address", string.IsNullOrWhiteSpace(energyObject.Address) ? (object)DBNull.Value : energyObject.Address);
            command.Parameters.AddWithValue("@objectType", energyObject.ObjectType);
            command.Parameters.AddWithValue("@powerCapacity", energyObject.PowerCapacity);
            command.Parameters.AddWithValue("@category", energyObject.Category);
            command.Parameters.AddWithValue("@notes", string.IsNullOrWhiteSpace(energyObject.Notes) ? (object)DBNull.Value : energyObject.Notes);
            command.Parameters.AddWithValue("@imagePath", string.IsNullOrWhiteSpace(energyObject.ImagePath) ? (object)DBNull.Value : energyObject.ImagePath);
            command.Parameters.AddWithValue("@isActive", energyObject.IsActive);
        }
    }
}
