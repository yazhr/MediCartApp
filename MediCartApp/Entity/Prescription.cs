using System;
using MediCartApp.Exceptions;

namespace MediCartApp.Entity
{
    public class Prescription
    {
        private int _prescriptionID;
        private Customer? _customer; // Composition: links back to the owning Customer
        private string _documentPath = string.Empty;
        private int? _verifiedBy;
        private DateOnly? _verifiedOn;
        private string _status = "Pending"; // Default status matches SQL table default

        public int PrescriptionID { get => _prescriptionID; set => _prescriptionID = value; }
        public Customer? Customer { get => _customer; set => _customer = value; }
        public string DocumentPath { get => _documentPath; set => _documentPath = value; }
        public int? VerifiedBy { get => _verifiedBy; set => _verifiedBy = value; }
        public DateOnly? VerifiedOn { get => _verifiedOn; set => _verifiedOn = value; }
        public string Status { get => _status; set => _status = value; }

        public Prescription() { }

        public Prescription(int prescriptionId, Customer? customer, string documentPath, string status = "Pending", int? verifiedBy = null, DateOnly? verifiedOn = null)
        {
            _prescriptionID = prescriptionId;
            _customer = customer;
            _documentPath = documentPath;
            _status = status;
            _verifiedBy = verifiedBy;
            _verifiedOn = verifiedOn;
        }

        // Domain method: approves a pending prescription; throws an exception if already verified
        public void Approve(int pharmacistId = 101)
        {
            if (pharmacistId <= 0)
                throw new ArgumentOutOfRangeException(nameof(pharmacistId), "Pharmacist ID must be positive.");

            // Business rule: a prescription cannot be approved twice (or approved after rejection)
            if (string.Equals(_status, "Approved", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(_status, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                throw new PrescriptionAlreadyVerifiedException(
                    $"Prescription #{_prescriptionID} is already '{_status}' and cannot be approved twice.");
            }

            _status = "Approved";
            _verifiedBy = pharmacistId;
            _verifiedOn = DateOnly.FromDateTime(DateTime.Today);
        }

        // Domain method: rejects a pending prescription; throws an exception if already verified
        public void Reject(int pharmacistId = 101)
        {
            if (pharmacistId <= 0)
                throw new ArgumentOutOfRangeException(nameof(pharmacistId), "Pharmacist ID must be positive.");

            if (string.Equals(_status, "Approved", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(_status, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                throw new PrescriptionAlreadyVerifiedException(
                    $"Prescription #{_prescriptionID} is already '{_status}' and cannot be modified.");
            }

            _status = "Rejected";
            _verifiedBy = pharmacistId;
            _verifiedOn = DateOnly.FromDateTime(DateTime.Today);
        }
    }
}