using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using MediCartApp.Entity;
using MediCartApp.Exceptions;

namespace MediCartApp.Dao
{
    public class WarehousService : IWarehousService
    {
        private readonly DatabaseContext _db;

        public WarehousService(DatabaseContext db) => _db = db;

        public Warehouse? GetWarehousById(int warehousId)
        {
            const string sql = "SELECT WarehouseID, WarehouseName, City FROM Warehous WHERE WarehouseID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", warehousId);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            int id = reader.GetInt32(0);
            string name = reader.GetString(1);
            string city = reader.GetString(2);
            return new Warehouse(id, name, city);
        }

        public List<Warehouse> GetAllWarehouses()
        {
            var list = new List<Warehouse>();
            const string sql = "SELECT WarehouseID, WarehouseName, City FROM Warehous";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int id = reader.GetInt32(0);
                string name = reader.GetString(1);
                string city = reader.GetString(2);
                list.Add(new Warehouse(id, name, city));
            }
            return list;
        }

        public bool AddWarehous(Warehouse warehousData)
        {
            ArgumentNullException.ThrowIfNull(warehousData);
            if (string.IsNullOrWhiteSpace(warehousData.WarehouseName) || string.IsNullOrWhiteSpace(warehousData.City))
                throw new ArgumentException("Warehouse name and city are required.", nameof(warehousData));

            const string sql = "INSERT INTO Warehous (WarehouseName, City) VALUES (@Name, @City)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Name", warehousData.WarehouseName);
            cmd.Parameters.AddWithValue("@City", warehousData.City);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool UpdateWarehous(Warehouse warehousData)
        {
            ArgumentNullException.ThrowIfNull(warehousData);
            if (warehousData.WarehouseID <= 0 || string.IsNullOrWhiteSpace(warehousData.WarehouseName) || string.IsNullOrWhiteSpace(warehousData.City))
                throw new ArgumentException("A valid warehouse ID, name, and city are required.", nameof(warehousData));

            const string sql = "UPDATE Warehous SET WarehouseName = @Name, City = @City WHERE WarehouseID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", warehousData.WarehouseID);
            cmd.Parameters.AddWithValue("@Name", warehousData.WarehouseName);
            cmd.Parameters.AddWithValue("@City", warehousData.City);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool DeleteWarehous(int warehousId)
        {
            const string sql = "DELETE FROM Warehous WHERE WarehouseID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", warehousId);
            return cmd.ExecuteNonQuery() > 0;
        }

        public void ReserveStock(int warehousId, Medicine medicine, int quantity)
        {
            ArgumentNullException.ThrowIfNull(medicine);
            if (warehousId <= 0 || medicine.MedicineID <= 0 || quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Warehouse ID, medicine ID, and quantity must be positive.");
            if (medicine.IsExpired())
                throw new ExpiredMedicineException($"Cannot reserve expired medicine '{medicine.Name}'.");

            using var transaction = _db.Connection.BeginTransaction(IsolationLevel.Serializable);
            try
            {
                var stockRows = new List<(int StockId, int Quantity)>();
                const string selectSql = @"SELECT StockID, QuantityAvailable FROM Stock WITH (UPDLOCK, HOLDLOCK)
                                           WHERE WarehouseID = @WhId AND MedicineID = @MedId ORDER BY StockID";
                using (var selectCmd = _db.CreateCommand(selectSql, transaction))
                {
                    selectCmd.Parameters.AddWithValue("@WhId", warehousId);
                    selectCmd.Parameters.AddWithValue("@MedId", medicine.MedicineID);
                    using var reader = selectCmd.ExecuteReader();
                    while (reader.Read())
                        stockRows.Add((reader.GetInt32(0), reader.GetInt32(1)));
                }

                long available = stockRows.Sum(row => (long)row.Quantity);
                if (available < quantity)
                    throw new InsufficientStockException($"Requested {quantity} units of '{medicine.Name}', but only {available} available.");

                int remaining = quantity;
                foreach (var row in stockRows)
                {
                    int reserved = Math.Min(remaining, row.Quantity);
                    if (reserved == 0)
                        continue;

                    using var updateCmd = _db.CreateCommand(
                        "UPDATE Stock SET QuantityAvailable = QuantityAvailable - @Qty WHERE StockID = @StockId", transaction);
                    updateCmd.Parameters.AddWithValue("@Qty", reserved);
                    updateCmd.Parameters.AddWithValue("@StockId", row.StockId);
                    updateCmd.ExecuteNonQuery();
                    remaining -= reserved;
                    if (remaining == 0)
                        break;
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public void ReleaseStock(int warehousId, Medicine medicine, int quantity)
        {
            ArgumentNullException.ThrowIfNull(medicine);
            if (warehousId <= 0 || medicine.MedicineID <= 0 || quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Warehouse ID, medicine ID, and quantity must be positive.");

            using var transaction = _db.Connection.BeginTransaction(IsolationLevel.Serializable);
            try
            {
                const string sql = @"UPDATE Stock
                                     SET QuantityAvailable = QuantityAvailable + @Qty
                                     WHERE StockID = (SELECT TOP (1) StockID FROM Stock WITH (UPDLOCK, HOLDLOCK)
                                                      WHERE WarehouseID = @WhId AND MedicineID = @MedId ORDER BY StockID);
                                     SELECT @@ROWCOUNT;";
                using var cmd = _db.CreateCommand(sql, transaction);
                cmd.Parameters.AddWithValue("@Qty", quantity);
                cmd.Parameters.AddWithValue("@WhId", warehousId);
                cmd.Parameters.AddWithValue("@MedId", medicine.MedicineID);
                if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                    throw new InvalidOperationException("No stock record exists for this medicine and warehouse.");
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public void Restock(int warehousId, int medicineId, int quantity, int maxCapacity = 500)
        {
            if (warehousId <= 0 || medicineId <= 0 || quantity <= 0 || maxCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "IDs, quantity, and capacity must be positive.");

            using var transaction = _db.Connection.BeginTransaction(IsolationLevel.Serializable);
            try
            {
                const string checkSql = "SELECT ISNULL(SUM(QuantityAvailable), 0) FROM Stock WITH (UPDLOCK, HOLDLOCK) WHERE WarehouseID = @WhId";
                long currentTotal;
                using (var checkCmd = _db.CreateCommand(checkSql, transaction))
                {
                    checkCmd.Parameters.AddWithValue("@WhId", warehousId);
                    currentTotal = Convert.ToInt64(checkCmd.ExecuteScalar());
                }

                if (currentTotal + quantity > maxCapacity)
                    throw new WarehouseCapacityException($"Restocking {quantity} units exceeds warehouse capacity of {maxCapacity}.");

                const string updateSql = @"UPDATE Stock SET QuantityAvailable = QuantityAvailable + @Qty
                                           WHERE StockID = (SELECT TOP (1) StockID FROM Stock WITH (UPDLOCK, HOLDLOCK)
                                                            WHERE WarehouseID = @WhId AND MedicineID = @MedId ORDER BY StockID)";
                using var updateCmd = _db.CreateCommand(updateSql, transaction);
                updateCmd.Parameters.AddWithValue("@Qty", quantity);
                updateCmd.Parameters.AddWithValue("@WhId", warehousId);
                updateCmd.Parameters.AddWithValue("@MedId", medicineId);
                if (updateCmd.ExecuteNonQuery() == 0)
                    throw new InvalidOperationException("No stock record exists for this medicine and warehouse.");
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private int GetAvailableQuantity(int warehouseId, int medicineId)
        {
            const string sql = "SELECT ISNULL(SUM(QuantityAvailable), 0) FROM Stock WHERE WarehouseID = @WhId AND MedicineID = @MedId";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@WhId", warehouseId);
            cmd.Parameters.AddWithValue("@MedId", medicineId);
            object? result = cmd.ExecuteScalar();
            return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
        }
    }
}