using System.Collections.Generic;
using Microsoft.Data.SqlClient;
using MediCartApp.Entity;
using MediCartApp.Exceptions;

namespace MediCartApp.Dao
{
    public class PrescriptionService : IPrescriptionService
    {
        private readonly DatabaseContext _db;

        public PrescriptionService(DatabaseContext db) => _db = db;

        public Prescription? GetPrescriptionById(int prescriptionId)
        {
            const string sql = @"SELECT p.PrescriptionID, p.DocumentPath, p.Status,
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
                    reader.GetInt32(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.IsDBNull(7) ? string.Empty : reader.GetString(7));

                return new Prescription(reader.GetInt32(0), customer, reader.GetString(1), reader.GetString(2));
            }
            return null;
        }

        public List<Prescription> GetAllPrescriptions()
        {
            var list = new List<Prescription>();
            const string sql = @"SELECT p.PrescriptionID, p.DocumentPath, p.Status,
                                        c.CustomerID, c.FirstName, c.LastName, c.Email, c.Address
                                 FROM Prescription p
                                 INNER JOIN Customer c ON p.CustomerID = c.CustomerID";
            using var cmd = _db.CreateCommand(sql);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var customer = new Customer(
                    reader.GetInt32(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.IsDBNull(7) ? string.Empty : reader.GetString(7));

                list.Add(new Prescription(reader.GetInt32(0), customer, reader.GetString(1), reader.GetString(2)));
            }
            return list;
        }

        public bool AddPrescription(Prescription prescriptionData)
        {
            const string sql = "INSERT INTO Prescription (PrescriptionID, CustomerID, DocumentPath, Status) VALUES (@Id, @CustId, @Path, @Status)";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", prescriptionData.PrescriptionID);
            cmd.Parameters.AddWithValue("@CustId", prescriptionData.Customer?.CustomerID ?? 0);
            cmd.Parameters.AddWithValue("@Path", prescriptionData.DocumentPath);
            cmd.Parameters.AddWithValue("@Status", prescriptionData.Status);
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool UpdatePrescription(Prescription prescriptionData)
        {
            const string sql = "UPDATE Prescription SET DocumentPath = @Path, Status = @Status WHERE PrescriptionID = @Id";
            using var cmd = _db.CreateCommand(sql);
            cmd.Parameters.AddWithValue("@Id", prescriptionData.PrescriptionID);
            cmd.Parameters.AddWithValue("@Path", prescriptionData.DocumentPath);
            cmd.Parameters.AddWithValue("@Status", prescriptionData.Status);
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

            UpdatePrescription(rx);
            return rx;
        }
    }
}