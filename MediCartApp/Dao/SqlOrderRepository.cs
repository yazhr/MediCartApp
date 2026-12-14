using System;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    public class SqlOrderRepository : IOrderRepository
    {
        private readonly DatabaseContext _db;

        public SqlOrderRepository(DatabaseContext db) => _db = db;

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
    }
}
