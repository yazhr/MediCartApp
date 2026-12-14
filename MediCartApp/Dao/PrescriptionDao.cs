using System;
using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    public class PrescriptionDao
    {
        private readonly DatabaseContext _db;

        public PrescriptionDao(DatabaseContext db) => _db = db;

        public Prescription? GetById(int prescriptionId)
        {
            const string sql = @"SELECT p.PrescriptionID, p.DocumentPath, p.Status, p.VerifiedBy, p.VerifiedOn,
                                        c.CustomerID, c.FirstName, c.LastName, c.Email, c.Address
                                 FROM Prescription p
                                 INNER JOIN Customer c ON p.CustomerID = c.CustomerID
                                 WHERE p.PrescriptionID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", prescriptionId);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapPrescription(reader) : null;
        }

        public List<Prescription> GetAll()
        {
            var prescriptions = new List<Prescription>();
            const string sql = @"SELECT p.PrescriptionID, p.DocumentPath, p.Status, p.VerifiedBy, p.VerifiedOn,
                                        c.CustomerID, c.FirstName, c.LastName, c.Email, c.Address
                                 FROM Prescription p
                                 INNER JOIN Customer c ON p.CustomerID = c.CustomerID
                                 ORDER BY p.PrescriptionID ASC";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                prescriptions.Add(MapPrescription(reader));
            return prescriptions;
        }

        public int? Add(Prescription prescription)
        {
            const string sql = @"INSERT INTO Prescription (CustomerID, DocumentPath, Status)
                                 OUTPUT INSERTED.PrescriptionID
                                 VALUES (@CustId, @Path, @Status)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@CustId", prescription.Customer!.CustomerID);
            cmd.Parameters.AddWithValue("@Path", prescription.DocumentPath);
            cmd.Parameters.AddWithValue("@Status", "Pending");
            object? result = cmd.ExecuteScalar();
            return result == null || result == DBNull.Value ? null : Convert.ToInt32(result);
        }

        public bool Update(Prescription prescription)
        {
            using var cmd = _db.CreateCommand("UPDATE Prescription SET DocumentPath = @Path WHERE PrescriptionID = @Id");
            cmd.Parameters.AddWithValue("@Id", prescription.PrescriptionID);
            cmd.Parameters.AddWithValue("@Path", prescription.DocumentPath);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Delete(int prescriptionId)
        {
            using var cmd = _db.CreateCommand("DELETE FROM Prescription WHERE PrescriptionID = @Id");
            cmd.Parameters.AddWithValue("@Id", prescriptionId);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool SaveVerification(Prescription prescription)
        {
            const string sql = @"UPDATE Prescription
                                 SET Status = @Status, VerifiedBy = @VerifiedBy, VerifiedOn = @VerifiedOn
                                 WHERE PrescriptionID = @Id AND Status = N'Pending'";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", prescription.PrescriptionID);
            cmd.Parameters.AddWithValue("@Status", prescription.Status);
            cmd.Parameters.AddWithValue("@VerifiedBy", (object?)prescription.VerifiedBy ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@VerifiedOn", (object?)prescription.VerifiedOn?.ToDateTime(TimeOnly.MinValue) ?? DBNull.Value);
            return cmd.ExecuteNonQuery() > 0;
        }

        private static Prescription MapPrescription(SqlDataReader reader)
        {
            var customer = new Customer(
                reader.GetInt32(5),
                reader.GetString(6),
                reader.GetString(7),
                reader.GetString(8),
                reader.IsDBNull(9) ? string.Empty : reader.GetString(9));

            return new Prescription(
                reader.GetInt32(0), customer,
                reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetInt32(3),
                reader.IsDBNull(4) ? null : DateOnly.FromDateTime(reader.GetDateTime(4)));
        }
    }
}
