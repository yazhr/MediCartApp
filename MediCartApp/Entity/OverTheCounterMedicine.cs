using System;
using MediCartApp.Exceptions;

namespace MediCartApp.Entity
{
    // Inherits from Medicine (Inheritance). Does not require a prescription.
    public class OverTheCounterMedicine : Medicine
    {
        // Default constructor calling the base Medicine() constructor
        public OverTheCounterMedicine() : base() => RequiresPrescription = false;

        // Parameterized constructor passing values up to the base Medicine(...) constructor
        public OverTheCounterMedicine(int medicineId, string name, decimal price, DateOnly expiryDate, int warehouseId = 0)
            : base(medicineId, name, price, expiryDate, warehouseId) => RequiresPrescription = false;

        // Polymorphic override: only checks if the medicine is expired before adding to cart
        public override string AddToCart()
        {
            if (IsExpired())
                throw new ExpiredMedicineException($"Cannot add expired OTC medicine '{Name}' (Expired on {ExpiryDate}).");

            return $"[OTC] '{Name}' ({UnitPrice}) added to cart.";
        }
    }
}