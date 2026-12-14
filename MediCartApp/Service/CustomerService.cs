using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using MediCartApp.Entity;
using MediCartApp.Dao;

namespace MediCartApp.Service
{
    public class CustomerService : ICustomerService
    {
        private readonly DatabaseContext _db;

        public CustomerService(DatabaseContext db) => _db = db;

        public Customer? GetCustomerById(int customerId)
        {
            const string sql = "SELECT CustomerID, FirstName, LastName, Email, Address FROM Customer WHERE CustomerID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", customerId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Customer(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.IsDBNull(4) ? string.Empty : reader.GetString(4)
                );
            }
            return null;
        }

        public List<Customer> GetAllCustomers()
        {
            var list = new List<Customer>();
            const string sql = "SELECT CustomerID, FirstName, LastName, Email, Address FROM Customer ORDER BY CustomerID ASC";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new Customer(
                    reader.GetInt32(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.IsDBNull(4) ? string.Empty : reader.GetString(4)
                ));
            }
            return list;
        }

        public bool AddCustomer(Customer customerData)
        {
            const string sql = @"INSERT INTO Customer (FirstName, LastName, Email, Address)
                                 VALUES (@FirstName, @LastName, @Email, @Address)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@FirstName", customerData.FirstName);
            cmd.Parameters.AddWithValue("@LastName", customerData.LastName);
            cmd.Parameters.AddWithValue("@Email", customerData.Email);
            cmd.Parameters.AddWithValue("@Address", customerData.Address);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool UpdateCustomer(Customer customerData)
        {
            const string sql = @"UPDATE Customer 
                                 SET FirstName = @FirstName, LastName = @LastName, Email = @Email, Address = @Address
                                 WHERE CustomerID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", customerData.CustomerID);
            cmd.Parameters.AddWithValue("@FirstName", customerData.FirstName);
            cmd.Parameters.AddWithValue("@LastName", customerData.LastName);
            cmd.Parameters.AddWithValue("@Email", customerData.Email);
            cmd.Parameters.AddWithValue("@Address", customerData.Address);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool DeleteCustomer(int customerId)
        {
            if (customerId <= 0)
                throw new ArgumentOutOfRangeException(nameof(customerId), "Customer ID must be positive.");

            using var transaction = _db.BeginTransaction();
            try
            {
                const string deleteOrderItemsSql = "DELETE FROM OrderItem WHERE OrderID IN (SELECT OrderID FROM [Order] WHERE CustomerID = @Id)";
                using (var orderItemCmd = _db.CreateCommand(deleteOrderItemsSql, transaction))
                {
                    orderItemCmd.Parameters.AddWithValue("@Id", customerId);
                    orderItemCmd.ExecuteNonQuery();
                }

                const string deleteOrdersSql = "DELETE FROM [Order] WHERE CustomerID = @Id";
                using (var orderCmd = _db.CreateCommand(deleteOrdersSql, transaction))
                {
                    orderCmd.Parameters.AddWithValue("@Id", customerId);
                    orderCmd.ExecuteNonQuery();
                }

                const string deletePrescriptionsSql = "DELETE FROM Prescription WHERE CustomerID = @Id";
                using (var prescriptionCmd = _db.CreateCommand(deletePrescriptionsSql, transaction))
                {
                    prescriptionCmd.Parameters.AddWithValue("@Id", customerId);
                    prescriptionCmd.ExecuteNonQuery();
                }

                const string deleteCustomerSql = "DELETE FROM Customer WHERE CustomerID = @Id";
                using var customerCmd = _db.CreateCommand(deleteCustomerSql, transaction);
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
    }
}