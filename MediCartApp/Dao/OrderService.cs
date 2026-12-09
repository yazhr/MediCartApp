using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.SqlClient;
using MediCartApp.Entity;
using MediCartApp.Exceptions;

namespace MediCartApp.Dao
{
    public class OrderService : IOrderService
    {
        private readonly DatabaseContext _db;

        public OrderService(DatabaseContext db) => _db = db;

        public Order? GetOrderById(int orderId)
        {
            const string sql = @"SELECT o.OrderID, o.OrderDate, o.TotalAmount, o.Status,
                                        c.CustomerID, c.FirstName, c.LastName, c.Email, c.Address
                                 FROM [Order] o
                                 INNER JOIN Customer c ON o.CustomerID = c.CustomerID
                                 WHERE o.OrderID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", orderId);

            int fetchedOrderId = 0;
            DateTime orderDate = DateTime.Now;
            decimal totalAmount = 0m;
            string status = "Pending";
            Customer? customer = null;

            using (var reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    fetchedOrderId = reader.GetInt32(0);
                    orderDate = reader.GetDateTime(1);
                    totalAmount = reader.GetDecimal(2);
                    status = reader.GetString(3);
                    customer = new Customer(
                        reader.GetInt32(4),
                        reader.GetString(5),
                        reader.GetString(6),
                        reader.GetString(7),
                        reader.IsDBNull(8) ? string.Empty : reader.GetString(8));
                }
            }

            if (customer != null)
            {
                var order = new Order(fetchedOrderId, customer);
                order.OrderDate = orderDate;
                order.TotalAmount = totalAmount;
                order.Status = status;
                return order;
            }
            return null;
        }

        public List<Order> GetAllOrders()
        {
            var list = new List<Order>();
            const string sql = @"SELECT o.OrderID, o.OrderDate, o.TotalAmount, o.Status,
                                        c.CustomerID, c.FirstName, c.LastName, c.Email, c.Address
                                 FROM [Order] o
                                 INNER JOIN Customer c ON o.CustomerID = c.CustomerID";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var customer = new Customer(
                    reader.GetInt32(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.GetString(7),
                    reader.IsDBNull(8) ? string.Empty : reader.GetString(8));

                var order = new Order(reader.GetInt32(0), customer);
                order.OrderDate = reader.GetDateTime(1);
                order.TotalAmount = reader.GetDecimal(2);
                order.Status = reader.GetString(3);
                list.Add(order);
            }
            return list;
        }

        public bool AddOrder(Order orderData)
        {
            const string sql = @"INSERT INTO [Order] (CustomerID, OrderDate, TotalAmount, Status)
                                 OUTPUT INSERTED.OrderID
                                 VALUES (@CustId, @Date, @Total, @Status)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@CustId", orderData.Customer?.CustomerID ?? 0);
            cmd.Parameters.AddWithValue("@Date", orderData.OrderDate);
            cmd.Parameters.AddWithValue("@Total", orderData.TotalAmount);
            cmd.Parameters.AddWithValue("@Status", orderData.Status);

            object? result = cmd.ExecuteScalar();
            if (result != null && result != DBNull.Value)
            {
                orderData.OrderID = Convert.ToInt32(result);
                return true;
            }
            return false;
        }

        public bool UpdateOrder(Order orderData)
        {
            const string sql = @"UPDATE [Order]
                                 SET TotalAmount = @Total, Status = @Status
                                 WHERE OrderID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", orderData.OrderID);
            cmd.Parameters.AddWithValue("@Total", orderData.TotalAmount);
            cmd.Parameters.AddWithValue("@Status", orderData.Status);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool DeleteOrder(int orderId)
        {
            const string sql = "DELETE FROM [Order] WHERE OrderID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", orderId);
            return cmd.ExecuteNonQuery() > 0;
        }

        public void AddItem(Order order, Medicine medicine)
        {
            if (medicine.IsExpired())
                throw new ExpiredMedicineException($"Medicine '{medicine.Name}' expired on {medicine.ExpiryDate}.");

            order.Items.Add(medicine);
            decimal finalPrice = medicine is PrescriptionMedicine ? medicine.Price * 1.12m : medicine.Price * 1.05m;
            order.TotalAmount += finalPrice;
        }

        public void Checkout(Order order)
        {
            bool needsRx = order.Items.Any(m => m is PrescriptionMedicine);
            if (needsRx && order.Customer != null)
            {
                var rxService = new PrescriptionService(_db);
                bool hasApprovedRx = rxService.GetAllPrescriptions()
                    .Any(p => p.Customer?.CustomerID == order.Customer.CustomerID
                           && p.Status.Equals("Approved", StringComparison.OrdinalIgnoreCase));

                if (!hasApprovedRx)
                    throw new PrescriptionRequiredException("An approved prescription is required to checkout prescription medicines.");
            }

            order.Checkout();
        }
    }
}