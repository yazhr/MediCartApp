using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using MediCartApp.Entity;
using MediCartApp.Dao;

namespace MediCartApp.Service
{
    public class StockService : IStockService
    {
        private readonly DatabaseContext _db;

        public StockService(DatabaseContext db) => _db = db;

        public Stock? GetStockById(int stockId)
        {
            const string sql = "SELECT StockID, MedicineID, WarehouseID, QuantityAvailable FROM Stock WHERE StockID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", stockId);
            using var reader = cmd.ExecuteReader();
            return reader.Read()
                ? new Stock(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3))
                : null;
        }

        public List<Stock> GetAllStocks()
        {
            var list = new List<Stock>();
            const string sql = "SELECT StockID, MedicineID, WarehouseID, QuantityAvailable FROM Stock ORDER BY StockID ASC";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                list.Add(new Stock(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3)));
            return list;
        }

        public bool AddStock(Stock stockData)
        {
            ArgumentNullException.ThrowIfNull(stockData);
            if (stockData.MedicineID <= 0 || stockData.WarehouseID <= 0 || stockData.QuantityAvailable < 0)
                throw new ArgumentOutOfRangeException(nameof(stockData), "Medicine, warehouse, and non-negative quantity are required.");

            const string sql = @"INSERT INTO Stock (MedicineID, WarehouseID, QuantityAvailable)
                                 OUTPUT INSERTED.StockID
                                 VALUES (@MedId, @WhId, @Qty)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@MedId", stockData.MedicineID);
            cmd.Parameters.AddWithValue("@WhId", stockData.WarehouseID);
            cmd.Parameters.AddWithValue("@Qty", stockData.QuantityAvailable);
            object? result = cmd.ExecuteScalar();
            if (result == null || result == DBNull.Value)
                return false;
            stockData.StockID = Convert.ToInt32(result);
            return true;
        }

        public bool UpdateStock(Stock stockData)
        {
            ArgumentNullException.ThrowIfNull(stockData);
            if (stockData.StockID <= 0 || stockData.MedicineID <= 0 || stockData.WarehouseID <= 0 || stockData.QuantityAvailable < 0)
                throw new ArgumentOutOfRangeException(nameof(stockData), "Stock, medicine, and warehouse IDs must be positive and quantity non-negative.");

            const string sql = @"UPDATE Stock
                                 SET MedicineID = @MedId, WarehouseID = @WhId, QuantityAvailable = @Qty
                                 WHERE StockID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", stockData.StockID);
            cmd.Parameters.AddWithValue("@MedId", stockData.MedicineID);
            cmd.Parameters.AddWithValue("@WhId", stockData.WarehouseID);
            cmd.Parameters.AddWithValue("@Qty", stockData.QuantityAvailable);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool DeleteStock(int stockId)
        {
            const string sql = "DELETE FROM Stock WHERE StockID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", stockId);
            return cmd.ExecuteNonQuery() > 0;
        }
    }
}