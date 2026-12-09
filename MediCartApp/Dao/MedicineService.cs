using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    public class MedicineService : IMedicineService
    {
        private readonly DatabaseContext _db;

        public MedicineService(DatabaseContext db) => _db = db;

        public Medicine? GetMedicineById(int medicineId)
        {
            const string sql = "SELECT MedicineID, Name, Price, ExpiryDate, WarehouseID FROM Medicine WHERE MedicineID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", medicineId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return MapMedicine(reader);
            }
            return null;
        }

        public List<Medicine> GetAllMedicines()
        {
            var list = new List<Medicine>();
            const string sql = "SELECT MedicineID, Name, Price, ExpiryDate, WarehouseID FROM Medicine";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                list.Add(MapMedicine(reader));
            }
            return list;
        }

        public bool AddMedicine(Medicine medicineData)
        {
            const string sql = @"INSERT INTO Medicine (Name, Price, ExpiryDate, WarehouseID)
                                 VALUES (@Name, @Price, @Expiry, @WhId)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Name", medicineData.Name);
            cmd.Parameters.AddWithValue("@Price", medicineData.Price);
            cmd.Parameters.AddWithValue("@Expiry", medicineData.ExpiryDate.ToDateTime(TimeOnly.MinValue));
            cmd.Parameters.AddWithValue("@WhId", medicineData.WarehouseID);

            return cmd.ExecuteNonQuery() > 0;
        }

        public bool UpdateMedicine(Medicine medicineData)
        {
            const string sql = @"UPDATE Medicine 
                                 SET Name = @Name, Price = @Price, ExpiryDate = @Expiry, WarehouseID = @WhId
                                 WHERE MedicineID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", medicineData.MedicineID);
            cmd.Parameters.AddWithValue("@Name", medicineData.Name);
            cmd.Parameters.AddWithValue("@Price", medicineData.Price);
            cmd.Parameters.AddWithValue("@Expiry", medicineData.ExpiryDate.ToDateTime(TimeOnly.MinValue));
            cmd.Parameters.AddWithValue("@WhId", medicineData.WarehouseID);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool DeleteMedicine(int medicineId)
        {
            const string sql = "DELETE FROM Medicine WHERE MedicineID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", medicineId);
            return cmd.ExecuteNonQuery() > 0;
        }

        private static Medicine MapMedicine(SqlDataReader reader)
        {
            int id = reader.GetInt32(0);
            string name = reader.GetString(1);
            decimal price = reader.GetDecimal(2);
            DateOnly expiry = DateOnly.FromDateTime(reader.GetDateTime(3));
            int whId = reader.GetInt32(4);

            // Instantiate subclass based on antibiotic/Rx naming or warehouse convention
            bool isRx = name.Contains("Amoxicillin", StringComparison.OrdinalIgnoreCase)
                     || name.Contains("Azithromycin", StringComparison.OrdinalIgnoreCase)
                     || name.Contains("Insulin", StringComparison.OrdinalIgnoreCase);

            return isRx
                ? new PrescriptionMedicine(id, name, price, expiry, whId)
                : new OverTheCounterMedicine(id, name, price, expiry, whId);
        }
    }
}