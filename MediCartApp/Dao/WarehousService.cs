using System;
using System.Collections.Generic;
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
            const string sql = "SELECT WarehouseID, WarehouseName, City FROM Warehouse WHERE WarehouseID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", warehousId);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return null;

            int id = reader.GetInt32(0);
            string name = reader.GetString(1);
            string city = reader.GetString(2);
            return new Warehouse(id, $"{name} ({city})");
        }

        public List<Warehouse> GetAllWarehouses()
        {
            var list = new List<Warehouse>();
            const string sql = "SELECT WarehouseID, WarehouseName, City FROM Warehouse";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int id = reader.GetInt32(0);
                string name = reader.GetString(1);
                string city = reader.GetString(2);
                list.Add(new Warehouse(id, $"{name} ({city})"));
            }
            return list;
        }

        public bool AddWarehous(Warehouse warehousData)
        {
            string city = GetWarehouseLocation(warehousData);
            string name = $"{city} Warehouse";
            const string sql = "INSERT INTO Warehouse (WarehouseName, City) VALUES (@Name, @City)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Name", name);
            cmd.Parameters.AddWithValue("@City", city);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool UpdateWarehous(Warehouse warehousData)
        {
            string city = GetWarehouseLocation(warehousData);
            string name = $"{city} Warehouse";
            const string sql = "UPDATE Warehouse SET WarehouseName = @Name, City = @City WHERE WarehouseID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", warehousData.WarehouseID);
            cmd.Parameters.AddWithValue("@Name", name);
            cmd.Parameters.AddWithValue("@City", city);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool DeleteWarehous(int warehousId)
        {
            const string sql = "DELETE FROM Warehouse WHERE WarehouseID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", warehousId);
            return cmd.ExecuteNonQuery() > 0;
        }

        public void ReserveStock(int warehousId, Medicine medicine, int quantity)
        {
            if (medicine.IsExpired())
                throw new ExpiredMedicineException($"Cannot reserve expired medicine '{medicine.Name}'.");

            const string checkSql = "SELECT QuantityAvailable FROM Stock WHERE WarehouseID = @WhId AND MedicineID = @MedId";
            using var checkCmd = _db.CreateCommand(checkSql);
            checkCmd.Parameters.AddWithValue("@WhId", warehousId);
            checkCmd.Parameters.AddWithValue("@MedId", medicine.MedicineID);

            object? result = checkCmd.ExecuteScalar();
            int available = result != null ? Convert.ToInt32(result) : 0;

            if (available < quantity)
                throw new InsufficientStockException($"Requested {quantity} units of '{medicine.Name}', but only {available} available.");

            const string updateSql = "UPDATE Stock SET QuantityAvailable = QuantityAvailable - @Qty WHERE WarehouseID = @WhId AND MedicineID = @MedId";
            using var updateCmd = _db.CreateCommand(updateSql);
            updateCmd.Parameters.AddWithValue("@Qty", quantity);
            updateCmd.Parameters.AddWithValue("@WhId", warehousId);
            updateCmd.Parameters.AddWithValue("@MedId", medicine.MedicineID);
            updateCmd.ExecuteNonQuery();
        }

        public void ReleaseStock(int warehousId, Medicine medicine, int quantity)
        {
            const string updateSql = "UPDATE Stock SET QuantityAvailable = QuantityAvailable + @Qty WHERE WarehouseID = @WhId AND MedicineID = @MedId";
            using var cmd = _db.CreateCommand(updateSql);
            cmd.Parameters.AddWithValue("@Qty", quantity);
            cmd.Parameters.AddWithValue("@WhId", warehousId);
            cmd.Parameters.AddWithValue("@MedId", medicine.MedicineID);
            cmd.ExecuteNonQuery();
        }

        public void Restock(int warehousId, int medicineId, int quantity, int maxCapacity = 500)
        {
            const string checkSql = "SELECT ISNULL(SUM(QuantityAvailable), 0) FROM Stock WHERE WarehouseID = @WhId";
            using var checkCmd = _db.CreateCommand(checkSql);
            checkCmd.Parameters.AddWithValue("@WhId", warehousId);
            int currentTotal = Convert.ToInt32(checkCmd.ExecuteScalar());

            if (currentTotal + quantity > maxCapacity)
                throw new WarehouseCapacityException($"Restocking {quantity} units exceeds warehouse capacity of {maxCapacity}.");

            const string updateSql = "UPDATE Stock SET QuantityAvailable = QuantityAvailable + @Qty WHERE WarehouseID = @WhId AND MedicineID = @MedId";
            using var cmd = _db.CreateCommand(updateSql);
            cmd.Parameters.AddWithValue("@Qty", quantity);
            cmd.Parameters.AddWithValue("@WhId", warehousId);
            cmd.Parameters.AddWithValue("@MedId", medicineId);
            cmd.ExecuteNonQuery();
        }

        private static string GetWarehouseLocation(Warehouse w)
        {
            var prop = w.GetType().GetProperty("Location")
                    ?? w.GetType().GetProperty("WarehouseLocation")
                    ?? w.GetType().GetProperty("City")
                    ?? w.GetType().GetProperty("Address");
            return prop?.GetValue(w)?.ToString() ?? $"Warehouse-{w.WarehouseID}";
        }
    }
}