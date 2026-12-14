using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    public class MedicineDao
    {
        private readonly DatabaseContext _db;

        public MedicineDao(DatabaseContext db) => _db = db;

        public Medicine? GetById(int medicineId)
        {
            const string sql = "SELECT MedicineID, Name, Price, ExpiryDate, WarehouseID, RequiresPrescription FROM Medicine WHERE MedicineID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", medicineId);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapMedicine(reader) : null;
        }

        public List<Medicine> GetAll()
        {
            var medicines = new List<Medicine>();
            const string sql = "SELECT MedicineID, Name, Price, ExpiryDate, WarehouseID, RequiresPrescription FROM Medicine ORDER BY MedicineID ASC";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                medicines.Add(MapMedicine(reader));
            return medicines;
        }

        public bool Add(Medicine medicine)
        {
            const string sql = @"INSERT INTO Medicine (Name, RequiresPrescription, Price, ExpiryDate, WarehouseID)
                                 VALUES (@Name, @RequiresPrescription, @Price, @Expiry, @WhId)";
            using var cmd = _db.CreateCommand(sql);
            AddMedicineParameters(cmd, medicine);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Update(Medicine medicine)
        {
            const string sql = @"UPDATE Medicine
                                 SET Name = @Name, RequiresPrescription = @RequiresPrescription, Price = @Price, ExpiryDate = @Expiry, WarehouseID = @WhId
                                 WHERE MedicineID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", medicine.MedicineID);
            AddMedicineParameters(cmd, medicine);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Delete(int medicineId)
        {
            using var cmd = _db.CreateCommand("DELETE FROM Medicine WHERE MedicineID = @Id");
            cmd.Parameters.AddWithValue("@Id", medicineId);
            return cmd.ExecuteNonQuery() > 0;
        }

        private static void AddMedicineParameters(SqlCommand cmd, Medicine medicine)
        {
            cmd.Parameters.AddWithValue("@Name", medicine.Name);
            cmd.Parameters.AddWithValue("@RequiresPrescription", medicine.RequiresPrescription);
            cmd.Parameters.AddWithValue("@Price", medicine.Price);
            cmd.Parameters.AddWithValue("@Expiry", medicine.ExpiryDate.ToDateTime(TimeOnly.MinValue));
            cmd.Parameters.AddWithValue("@WhId", medicine.WarehouseID);
        }

        private static Medicine MapMedicine(SqlDataReader reader)
        {
            int id = reader.GetInt32(0);
            string name = reader.GetString(1);
            decimal price = reader.GetDecimal(2);
            DateOnly expiry = DateOnly.FromDateTime(reader.GetDateTime(3));
            int warehouseId = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
            bool requiresPrescription = reader.GetBoolean(5);

            return requiresPrescription
                ? new PrescriptionMedicine(id, name, price, expiry, warehouseId)
                : new OverTheCounterMedicine(id, name, price, expiry, warehouseId);
        }
    }
}
