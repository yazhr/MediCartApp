using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.Data.SqlClient;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    public class SqlOrderRepository : IOrderDao
    {
        private readonly DatabaseContext _db;
        private readonly PrescriptionDao _prescriptionDao;

        public SqlOrderRepository(DatabaseContext db)
        {
            _db = db;
            _prescriptionDao = new PrescriptionDao(db);
        }

        public Order? GetById(int orderId)
        {
            const string sql = @"SELECT o.OrderID, o.OrderDate, o.TotalAmount, o.Status, o.PrescriptionID,
                                        c.CustomerID, c.FirstName, c.LastName, c.Email, c.Address
                                 FROM [Order] o
                                 INNER JOIN Customer c ON o.CustomerID = c.CustomerID
                                 WHERE o.OrderID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", orderId);
            Order? order = null;
            int? prescriptionId = null;
            using (var reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    order = MapOrder(reader);
                    prescriptionId = reader.IsDBNull(4) ? null : reader.GetInt32(4);
                }
            }

            if (order != null)
                LoadOrderDetails(order, prescriptionId);
            return order;
        }

        public List<Order> GetAll()
        {
            var orders = new List<Order>();
            var prescriptionIds = new List<int?>();
            const string sql = @"SELECT o.OrderID, o.OrderDate, o.TotalAmount, o.Status, o.PrescriptionID,
                                        c.CustomerID, c.FirstName, c.LastName, c.Email, c.Address
                                 FROM [Order] o
                                 INNER JOIN Customer c ON o.CustomerID = c.CustomerID
                                 ORDER BY o.OrderID";
            using (var cmd = _db.CreateCommand(sql))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    orders.Add(MapOrder(reader));
                    prescriptionIds.Add(reader.IsDBNull(4) ? null : reader.GetInt32(4));
                }
            }

            for (int i = 0; i < orders.Count; i++)
                LoadOrderDetails(orders[i], prescriptionIds[i]);
            return orders;
        }

        public bool SaveOrder(Order orderData)
        {
            using var transaction = _db.BeginTransaction();
            try
            {
                const string sql = @"INSERT INTO [Order] (CustomerID, OrderDate, PrescriptionID, Status, TotalAmount)
                                     OUTPUT INSERTED.OrderID
                                     VALUES (@CustId, @Date, @PrescriptionId, @Status, @Total)";
                using (var cmd = _db.CreateCommand(sql, transaction))
                {
                    cmd.Parameters.AddWithValue("@CustId", orderData.Customer!.CustomerID);
                    cmd.Parameters.AddWithValue("@Date", orderData.OrderDate);
                    cmd.Parameters.AddWithValue("@PrescriptionId", (object?)orderData.Prescription?.PrescriptionID ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Status", orderData.Status);
                    cmd.Parameters.AddWithValue("@Total", orderData.TotalAmount);
                    object? result = cmd.ExecuteScalar();
                    if (result == null || result == DBNull.Value)
                    {
                        transaction.Rollback();
                        return false;
                    }
                    orderData.OrderID = Convert.ToInt32(result);
                }

                const string itemSql = "INSERT INTO OrderItem (OrderID, MedicineID, Quantity) VALUES (@OrderId, @MedicineId, 1)";
                foreach (Medicine medicine in orderData.Items)
                {
                    using var itemCmd = _db.CreateCommand(itemSql, transaction);
                    itemCmd.Parameters.AddWithValue("@OrderId", orderData.OrderID);
                    itemCmd.Parameters.AddWithValue("@MedicineId", medicine.MedicineID);
                    itemCmd.ExecuteNonQuery();
                }

                transaction.Commit();
                return true;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public bool Update(Order order)
        {
            const string sql = @"UPDATE [Order]
                                 SET TotalAmount = @Total, Status = @Status, PrescriptionID = @PrescriptionId
                                 WHERE OrderID = @Id
                                   AND (@Status <> N'Shipped' OR Status = N'Shipped')";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", order.OrderID);
            cmd.Parameters.AddWithValue("@Total", order.TotalAmount);
            cmd.Parameters.AddWithValue("@Status", order.Status);
            cmd.Parameters.AddWithValue("@PrescriptionId", (object?)order.Prescription?.PrescriptionID ?? DBNull.Value);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Delete(int orderId)
        {
            using var transaction = _db.BeginTransaction();
            try
            {
                using (var itemCmd = _db.CreateCommand("DELETE FROM OrderItem WHERE OrderID = @Id", transaction))
                {
                    itemCmd.Parameters.AddWithValue("@Id", orderId);
                    itemCmd.ExecuteNonQuery();
                }

                using var orderCmd = _db.CreateCommand("DELETE FROM [Order] WHERE OrderID = @Id", transaction);
                orderCmd.Parameters.AddWithValue("@Id", orderId);
                bool deleted = orderCmd.ExecuteNonQuery() > 0;
                transaction.Commit();
                return deleted;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public OrderCheckoutResult Checkout(Order order)
        {
            using var transaction = _db.Connection.BeginTransaction(IsolationLevel.Serializable);
            try
            {
                foreach (var group in order.Items.GroupBy(item => new { item.MedicineID, item.WarehouseID }))
                {
                    var stockRows = new List<(int StockId, int Quantity)>();
                    const string selectSql = @"SELECT StockID, QuantityAvailable FROM Stock WITH (UPDLOCK, HOLDLOCK)
                                               WHERE WarehouseID = @WarehouseId AND MedicineID = @MedicineId ORDER BY StockID";
                    using (var selectCmd = _db.CreateCommand(selectSql, transaction))
                    {
                        selectCmd.Parameters.AddWithValue("@WarehouseId", group.Key.WarehouseID);
                        selectCmd.Parameters.AddWithValue("@MedicineId", group.Key.MedicineID);
                        using var reader = selectCmd.ExecuteReader();
                        while (reader.Read())
                            stockRows.Add((reader.GetInt32(0), reader.GetInt32(1)));
                    }

                    int requested = group.Count();
                    long available = stockRows.Sum(row => (long)row.Quantity);
                    if (available < requested)
                    {
                        transaction.Rollback();
                        return new OrderCheckoutResult(group.Key.MedicineID, group.Key.WarehouseID, requested, available, true);
                    }

                    int remaining = requested;
                    foreach (var row in stockRows)
                    {
                        int reserved = Math.Min(remaining, row.Quantity);
                        if (reserved == 0)
                            continue;

                        using var updateStock = _db.CreateCommand(
                            "UPDATE Stock SET QuantityAvailable = QuantityAvailable - @Quantity WHERE StockID = @StockId", transaction);
                        updateStock.Parameters.AddWithValue("@Quantity", reserved);
                        updateStock.Parameters.AddWithValue("@StockId", row.StockId);
                        updateStock.ExecuteNonQuery();
                        remaining -= reserved;
                        if (remaining == 0)
                            break;
                    }
                }

                const string updateOrderSql = "UPDATE [Order] SET Status = @Status, TotalAmount = @Total WHERE OrderID = @Id";
                using var updateOrder = _db.CreateCommand(updateOrderSql, transaction);
                updateOrder.Parameters.AddWithValue("@Status", order.Status);
                updateOrder.Parameters.AddWithValue("@Total", order.TotalAmount);
                updateOrder.Parameters.AddWithValue("@Id", order.OrderID);
                if (updateOrder.ExecuteNonQuery() == 0)
                {
                    transaction.Rollback();
                    return new OrderCheckoutResult(null, 0, 0, 0, false);
                }

                transaction.Commit();
                return new OrderCheckoutResult(null, 0, 0, 0, true);
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private void LoadOrderDetails(Order order, int? prescriptionId)
        {
            if (prescriptionId.HasValue)
                order.Prescription = _prescriptionDao.GetById(prescriptionId.Value);

            const string sql = @"SELECT m.MedicineID, m.Name, m.Price, m.ExpiryDate, m.WarehouseID,
                                        m.RequiresPrescription, oi.Quantity
                                 FROM OrderItem oi
                                 INNER JOIN Medicine m ON m.MedicineID = oi.MedicineID
                                 WHERE oi.OrderID = @OrderId
                                 ORDER BY m.MedicineID ASC";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@OrderId", order.OrderID);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int medicineId = reader.GetInt32(0);
                string name = reader.GetString(1);
                decimal price = reader.GetDecimal(2);
                DateOnly expiryDate = DateOnly.FromDateTime(reader.GetDateTime(3));
                int warehouseId = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
                bool requiresPrescription = reader.GetBoolean(5);
                int quantity = reader.GetInt32(6);
                for (int i = 0; i < quantity; i++)
                {
                    Medicine medicine = requiresPrescription
                        ? new PrescriptionMedicine(medicineId, name, price, expiryDate, warehouseId, order.Prescription)
                        : new OverTheCounterMedicine(medicineId, name, price, expiryDate, warehouseId);
                    order.Items.Add(medicine);
                }
            }
        }

        private static Order MapOrder(SqlDataReader reader)
        {
            var customer = new Customer(
                reader.GetInt32(5),
                reader.GetString(6),
                reader.GetString(7),
                reader.GetString(8),
                reader.IsDBNull(9) ? string.Empty : reader.GetString(9));
            var order = new Order(reader.GetInt32(0), customer);
            order.OrderDate = reader.GetDateTime(1);
            order.TotalAmount = reader.GetDecimal(2);
            order.Status = reader.GetString(3);
            return order;
        }
    }
}
