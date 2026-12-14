using System;
using System.Collections.Generic;
using System.Data;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    public class WarehouseDao
    {
        private readonly DatabaseContext _db;

        public WarehouseDao(DatabaseContext db) => _db = db;

        public Warehouse? GetById(int warehouseId)
        {
            using var cmd = _db.CreateCommand("SELECT WarehouseID, WarehouseName, City FROM Warehous WHERE WarehouseID = @Id");
            cmd.Parameters.AddWithValue("@Id", warehouseId);
            using var reader = cmd.ExecuteReader();
            return reader.Read()
                ? new Warehouse(reader.GetInt32(0), reader.GetString(1), reader.GetString(2))
                : null;
        }

        public List<Warehouse> GetAll()
        {
            var warehouses = new List<Warehouse>();
            using var cmd = _db.CreateCommand("SELECT WarehouseID, WarehouseName, City FROM Warehous ORDER BY WarehouseID ASC");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                warehouses.Add(new Warehouse(reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));
            return warehouses;
        }

        public bool Add(Warehouse warehouse)
        {
            using var cmd = _db.CreateCommand("INSERT INTO Warehous (WarehouseName, City) VALUES (@Name, @City)");
            cmd.Parameters.AddWithValue("@Name", warehouse.WarehouseName);
            cmd.Parameters.AddWithValue("@City", warehouse.City);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Update(Warehouse warehouse)
        {
            using var cmd = _db.CreateCommand("UPDATE Warehous SET WarehouseName = @Name, City = @City WHERE WarehouseID = @Id");
            cmd.Parameters.AddWithValue("@Id", warehouse.WarehouseID);
            cmd.Parameters.AddWithValue("@Name", warehouse.WarehouseName);
            cmd.Parameters.AddWithValue("@City", warehouse.City);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Delete(int warehouseId)
        {
            using var cmd = _db.CreateCommand("DELETE FROM Warehous WHERE WarehouseID = @Id");
            cmd.Parameters.AddWithValue("@Id", warehouseId);
            return cmd.ExecuteNonQuery() > 0;
        }

        public long ReserveStock(int warehouseId, int medicineId, int quantity)
        {
            using var transaction = _db.Connection.BeginTransaction(IsolationLevel.Serializable);
            try
            {
                var stockRows = new List<(int StockId, int Quantity)>();
                const string selectSql = @"SELECT StockID, QuantityAvailable FROM Stock WITH (UPDLOCK, HOLDLOCK)
                                           WHERE WarehouseID = @WhId AND MedicineID = @MedId ORDER BY StockID";
                using (var selectCmd = _db.CreateCommand(selectSql, transaction))
                {
                    selectCmd.Parameters.AddWithValue("@WhId", warehouseId);
                    selectCmd.Parameters.AddWithValue("@MedId", medicineId);
                    using var reader = selectCmd.ExecuteReader();
                    while (reader.Read())
                        stockRows.Add((reader.GetInt32(0), reader.GetInt32(1)));
                }

                long available = stockRows.Sum(row => (long)row.Quantity);
                if (available < quantity)
                {
                    transaction.Rollback();
                    return available;
                }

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
                return available;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public bool ReleaseStock(int warehouseId, int medicineId, int quantity)
        {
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
                cmd.Parameters.AddWithValue("@WhId", warehouseId);
                cmd.Parameters.AddWithValue("@MedId", medicineId);
                bool updated = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                transaction.Commit();
                return updated;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public (long CurrentTotal, bool HasStockRecord) Restock(int warehouseId, int medicineId, int quantity, int maxCapacity)
        {
            using var transaction = _db.Connection.BeginTransaction(IsolationLevel.Serializable);
            try
            {
                const string checkSql = "SELECT ISNULL(SUM(QuantityAvailable), 0) FROM Stock WITH (UPDLOCK, HOLDLOCK) WHERE WarehouseID = @WhId";
                long currentTotal;
                using (var checkCmd = _db.CreateCommand(checkSql, transaction))
                {
                    checkCmd.Parameters.AddWithValue("@WhId", warehouseId);
                    currentTotal = Convert.ToInt64(checkCmd.ExecuteScalar());
                }

                if (currentTotal + quantity > maxCapacity)
                {
                    transaction.Rollback();
                    return (currentTotal, true);
                }

                const string updateSql = @"UPDATE Stock SET QuantityAvailable = QuantityAvailable + @Qty
                                           WHERE StockID = (SELECT TOP (1) StockID FROM Stock WITH (UPDLOCK, HOLDLOCK)
                                                            WHERE WarehouseID = @WhId AND MedicineID = @MedId ORDER BY StockID)";
                using var updateCmd = _db.CreateCommand(updateSql, transaction);
                updateCmd.Parameters.AddWithValue("@Qty", quantity);
                updateCmd.Parameters.AddWithValue("@WhId", warehouseId);
                updateCmd.Parameters.AddWithValue("@MedId", medicineId);
                bool updated = updateCmd.ExecuteNonQuery() > 0;
                transaction.Commit();
                return (currentTotal, updated);
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}
