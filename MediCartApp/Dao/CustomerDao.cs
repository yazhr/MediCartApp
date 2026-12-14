using System;
using System.Collections.Generic;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    public class CustomerDao
    {
        private readonly DatabaseContext _db;

        public CustomerDao(DatabaseContext db) => _db = db;

        public Customer? GetById(int customerId)
        {
            const string sql = "SELECT CustomerID, FirstName, LastName, Email, Address FROM Customer WHERE CustomerID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", customerId);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapCustomer(reader) : null;
        }

        public List<Customer> GetAll()
        {
            var customers = new List<Customer>();
            const string sql = "SELECT CustomerID, FirstName, LastName, Email, Address FROM Customer ORDER BY CustomerID ASC";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                customers.Add(MapCustomer(reader));
            return customers;
        }

        public bool Add(Customer customer)
        {
            const string sql = @"INSERT INTO Customer (FirstName, LastName, Email, Address)
                                 VALUES (@FirstName, @LastName, @Email, @Address)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@FirstName", customer.FirstName);
            cmd.Parameters.AddWithValue("@LastName", customer.LastName);
            cmd.Parameters.AddWithValue("@Email", customer.Email);
            cmd.Parameters.AddWithValue("@Address", customer.Address);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Update(Customer customer)
        {
            const string sql = @"UPDATE Customer
                                 SET FirstName = @FirstName, LastName = @LastName, Email = @Email, Address = @Address
                                 WHERE CustomerID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", customer.CustomerID);
            cmd.Parameters.AddWithValue("@FirstName", customer.FirstName);
            cmd.Parameters.AddWithValue("@LastName", customer.LastName);
            cmd.Parameters.AddWithValue("@Email", customer.Email);
            cmd.Parameters.AddWithValue("@Address", customer.Address);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Delete(int customerId)
        {
            using var transaction = _db.BeginTransaction();
            try
            {
                using (var orderItemCmd = _db.CreateCommand(
                    "DELETE FROM OrderItem WHERE OrderID IN (SELECT OrderID FROM [Order] WHERE CustomerID = @Id)", transaction))
                {
                    orderItemCmd.Parameters.AddWithValue("@Id", customerId);
                    orderItemCmd.ExecuteNonQuery();
                }

                using (var orderCmd = _db.CreateCommand("DELETE FROM [Order] WHERE CustomerID = @Id", transaction))
                {
                    orderCmd.Parameters.AddWithValue("@Id", customerId);
                    orderCmd.ExecuteNonQuery();
                }

                using (var prescriptionCmd = _db.CreateCommand("DELETE FROM Prescription WHERE CustomerID = @Id", transaction))
                {
                    prescriptionCmd.Parameters.AddWithValue("@Id", customerId);
                    prescriptionCmd.ExecuteNonQuery();
                }

                using var customerCmd = _db.CreateCommand("DELETE FROM Customer WHERE CustomerID = @Id", transaction);
                customerCmd.Parameters.AddWithValue("@Id", customerId);
                bool deleted = customerCmd.ExecuteNonQuery() > 0;
                transaction.Commit();
                return deleted;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public bool UploadPrescription(int customerId, Prescription prescription)
        {
            const string sql = @"INSERT INTO Prescription (CustomerID, DocumentPath, Status)
                                 VALUES (@CustId, @Path, @Status)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@CustId", customerId);
            cmd.Parameters.AddWithValue("@Path", prescription.DocumentPath);
            cmd.Parameters.AddWithValue("@Status", "Pending");
            return cmd.ExecuteNonQuery() > 0;
        }

        private static Customer MapCustomer(System.Data.Common.DbDataReader reader)
        {
            return new Customer(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? string.Empty : reader.GetString(4));
        }
    }
}
