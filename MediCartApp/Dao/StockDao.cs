using System.Collections.Generic;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    public class StockDao
    {
        private readonly DatabaseContext _db;

        public StockDao(DatabaseContext db) => _db = db;

        public Stock? GetById(int stockId)
        {
            using var cmd = _db.CreateCommand("SELECT StockID, MedicineID, WarehouseID, QuantityAvailable FROM Stock WHERE StockID = @Id");
            cmd.Parameters.AddWithValue("@Id", stockId);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapStock(reader) : null;
        }

        public List<Stock> GetAll()
        {
            var stocks = new List<Stock>();
            using var cmd = _db.CreateCommand("SELECT StockID, MedicineID, WarehouseID, QuantityAvailable FROM Stock ORDER BY StockID ASC");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                stocks.Add(MapStock(reader));
            return stocks;
        }

        public int? Add(Stock stock)
        {
            const string sql = @"INSERT INTO Stock (MedicineID, WarehouseID, QuantityAvailable)
                                 OUTPUT INSERTED.StockID
                                 VALUES (@MedId, @WhId, @Qty)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@MedId", stock.MedicineID);
            cmd.Parameters.AddWithValue("@WhId", stock.WarehouseID);
            cmd.Parameters.AddWithValue("@Qty", stock.QuantityAvailable);
            object? result = cmd.ExecuteScalar();
            return result == null || result == System.DBNull.Value ? null : System.Convert.ToInt32(result);
        }

        public bool Update(Stock stock)
        {
            const string sql = @"UPDATE Stock
                                 SET MedicineID = @MedId, WarehouseID = @WhId, QuantityAvailable = @Qty
                                 WHERE StockID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", stock.StockID);
            cmd.Parameters.AddWithValue("@MedId", stock.MedicineID);
            cmd.Parameters.AddWithValue("@WhId", stock.WarehouseID);
            cmd.Parameters.AddWithValue("@Qty", stock.QuantityAvailable);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Delete(int stockId)
        {
            using var cmd = _db.CreateCommand("DELETE FROM Stock WHERE StockID = @Id");
            cmd.Parameters.AddWithValue("@Id", stockId);
            return cmd.ExecuteNonQuery() > 0;
        }

        private static Stock MapStock(System.Data.Common.DbDataReader reader)
        {
            return new Stock(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3));
        }
    }
}
