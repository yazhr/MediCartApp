using System;
using MediCartApp.Exceptions;

namespace MediCartApp.Entity
{
    // Inherits from Medicine (Inheritance). Requires an approved Prescription before adding to cart.
    public class PrescriptionMedicine : Medicine
    {
        // Composition ("has-a" relationship): holds a reference to a Prescription object
        private Prescription? _attachedPrescription;

        public Prescription? AttachedPrescription
        {
            get => _attachedPrescription;
            set => _attachedPrescription = value;
        }

        public PrescriptionMedicine() : base() => RequiresPrescription = true;

        public PrescriptionMedicine(int medicineId, string name, decimal price, DateOnly expiryDate, int warehouseId = 0, Prescription? prescription = null)
            : base(medicineId, name, price, expiryDate, warehouseId)
        {
            RequiresPrescription = true;
            _attachedPrescription = prescription;
        }

        // Domain method: attaches and validates whether a given prescription is Approved
        public bool VerifyPrescription(Prescription? prescription)
        {
            if (prescription == null)
                return false;

            if (string.Equals(prescription.Status, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                _attachedPrescription = prescription;
                return true;
            }

            return false;
        }

        // Polymorphic override: blocks expired items AND blocks items without an Approved prescription
        public override string AddToCart()
        {
            if (IsExpired())
                throw new ExpiredMedicineException($"Cannot add expired prescription medicine '{Name}' (Expired on {ExpiryDate}).");

            if (_attachedPrescription == null || !string.Equals(_attachedPrescription.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                throw new PrescriptionRequiredException($"Cannot add '{Name}' to cart without an approved prescription.");

            return $"[Rx] '{Name}' ({UnitPrice}) added to cart with approved Prescription #{_attachedPrescription.PrescriptionID}.";
        }
    }
}