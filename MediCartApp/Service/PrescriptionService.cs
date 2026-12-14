using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using MediCartApp.Entity;
using MediCartApp.Exceptions;
using MediCartApp.Dao;

namespace MediCartApp.Service
{
    public class PrescriptionService : IPrescriptionService
    {
        private readonly DatabaseContext _db;

        public PrescriptionService(DatabaseContext db) => _db = db;

        public Prescription? GetPrescriptionById(int prescriptionId)
        {
            const string sql = @"SELECT p.PrescriptionID, p.DocumentPath, p.Status, p.VerifiedBy, p.VerifiedOn,
                                        c.CustomerID, c.FirstName, c.LastName, c.Email, c.Address
                                 FROM Prescription p
                                 INNER JOIN Customer c ON p.CustomerID = c.CustomerID
                                 WHERE p.PrescriptionID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", prescriptionId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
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
            return null;
        }

        public List<Prescription> GetAllPrescriptions()
        {
            var list = new List<Prescription>();
            const string sql = @"SELECT p.PrescriptionID, p.DocumentPath, p.Status, p.VerifiedBy, p.VerifiedOn,
                                                c.CustomerID, c.FirstName, c.LastName, c.Email, c.Address
                                        FROM Prescription p
                                        INNER JOIN Customer c ON p.CustomerID = c.CustomerID
                                        ORDER BY p.PrescriptionID ASC";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var customer = new Customer(
                    reader.GetInt32(5),
                    reader.GetString(6),
                    reader.GetString(7),
                    reader.GetString(8),
                    reader.IsDBNull(9) ? string.Empty : reader.GetString(9));

                list.Add(new Prescription(
                    reader.GetInt32(0), customer,
                    reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                    reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    reader.IsDBNull(4) ? null : DateOnly.FromDateTime(reader.GetDateTime(4))));
            }
            return list;
        }

        public bool AddPrescription(Prescription prescriptionData)
        {
            ArgumentNullException.ThrowIfNull(prescriptionData);
            if (prescriptionData.Customer == null || prescriptionData.Customer.CustomerID <= 0 || string.IsNullOrWhiteSpace(prescriptionData.DocumentPath))
                throw new ArgumentException("A customer and prescription document path are required.", nameof(prescriptionData));

            const string sql = @"INSERT INTO Prescription (CustomerID, DocumentPath, Status)
                                 OUTPUT INSERTED.PrescriptionID
                                 VALUES (@CustId, @Path, @Status)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@CustId", prescriptionData.Customer.CustomerID);
            cmd.Parameters.AddWithValue("@Path", prescriptionData.DocumentPath);
            cmd.Parameters.AddWithValue("@Status", "Pending");
            object? result = cmd.ExecuteScalar();
            if (result == null || result == DBNull.Value)
                return false;
            prescriptionData.PrescriptionID = Convert.ToInt32(result);
            prescriptionData.Status = "Pending";
            prescriptionData.VerifiedBy = null;
            prescriptionData.VerifiedOn = null;
            return true;
        }

        public bool UpdatePrescription(Prescription prescriptionData)
        {
            ArgumentNullException.ThrowIfNull(prescriptionData);
            if (prescriptionData.PrescriptionID <= 0 || string.IsNullOrWhiteSpace(prescriptionData.DocumentPath))
                throw new ArgumentException("A valid prescription ID and document path are required.", nameof(prescriptionData));

            const string sql = "UPDATE Prescription SET DocumentPath = @Path WHERE PrescriptionID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", prescriptionData.PrescriptionID);
            cmd.Parameters.AddWithValue("@Path", prescriptionData.DocumentPath);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool DeletePrescription(int prescriptionId)
        {
            const string sql = "DELETE FROM Prescription WHERE PrescriptionID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", prescriptionId);
            return cmd.ExecuteNonQuery() > 0;
        }

        public Prescription Verify(int prescriptionId, int pharmacistId, bool isApproved)
        {
            var rx = GetPrescriptionById(prescriptionId)
                ?? throw new PrescriptionRequiredException($"Prescription #{prescriptionId} not found.");

            // Domain rule: throws PrescriptionAlreadyVerifiedException if already Approved or Rejected
            if (isApproved)
                rx.Approve(pharmacistId);
            else
                rx.Reject(pharmacistId);

            const string sql = @"UPDATE Prescription
                                 SET Status = @Status, VerifiedBy = @VerifiedBy, VerifiedOn = @VerifiedOn
                                 WHERE PrescriptionID = @Id AND Status = N'Pending'";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", prescriptionId);
            cmd.Parameters.AddWithValue("@Status", rx.Status);
            cmd.Parameters.AddWithValue("@VerifiedBy", (object?)rx.VerifiedBy ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@VerifiedOn", (object?)rx.VerifiedOn?.ToDateTime(TimeOnly.MinValue) ?? DBNull.Value);
            if (cmd.ExecuteNonQuery() == 0)
            {
                var current = GetPrescriptionById(prescriptionId);
                throw new PrescriptionAlreadyVerifiedException($"Prescription #{prescriptionId} is already '{current?.Status ?? "unavailable"}'.");
            }
            return rx;
        }
    }
}