using System;
using MediCartApp.Exceptions;

namespace MediCartApp.Entity
{
    // 'abstract' means you cannot create a raw 'new Medicine()' directly;
    // you must create either OverTheCounterMedicine or PrescriptionMedicine.
    public abstract class Medicine : ICartItem
    {
        // Private backing fields (Encapsulation: protects data from direct invalid modification)
        private int _medicineID;
        private string _name = string.Empty;
        private decimal _price;
        private DateOnly _expiryDate;
        private int _warehouseID;
        private bool _requiresPrescription;

        // Public properties exposing the private fields safely
        public int MedicineID
        {
            get => _medicineID;
            set => _medicineID = value;
        }

        public string Name
        {
            get => _name;
            set
            {
                // Validation rule: reject null, empty, or whitespace-only names
                if (string.IsNullOrWhiteSpace(value))
                    throw new InvalidMedicineDataException("Medicine name cannot be null or empty.");
                _name = value;
            }
        }

        public decimal Price
        {
            get => _price;
            set
            {
                // Validation rule: price can never be negative
                if (value < 0)
                    throw new InvalidMedicineDataException("Medicine price must be non-negative.");
                _price = value;
            }
        }

        public DateOnly ExpiryDate
        {
            get => _expiryDate;
            set => _expiryDate = value;
        }

        public int WarehouseID
        {
            get => _warehouseID;
            set => _warehouseID = value;
        }

        public bool RequiresPrescription
        {
            get => _requiresPrescription;
            set => _requiresPrescription = value;
        }

        // Helper property returning the price wrapped in our immutable Money value object
        public Money UnitPrice => new Money(_price);

        // Default constructor (required by specification)
        protected Medicine()
        {
            _name = "Unnamed Medicine";
            _price = 0m;
            _expiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1));
        }

        // Parameterized constructor (uses properties so validation rules run automatically)
        protected Medicine(int medicineId, string name, decimal price, DateOnly expiryDate, int warehouseId = 0)
        {
            MedicineID = medicineId;
            Name = name;
            Price = price;
            ExpiryDate = expiryDate;
            WarehouseID = warehouseId;
        }

        // Domain method: returns true if the medicine's expiry date is earlier than today
        public bool IsExpired()
        {
            return ExpiryDate < DateOnly.FromDateTime(DateTime.Today);
        }

        // Domain method: returns true if the medicine is not yet expired, but will expire within 'days'
        public bool IsNearExpiry(int days)
        {
            if (days < 0)
                return false;

            int daysUntilExpiry = ExpiryDate.DayNumber - DateOnly.FromDateTime(DateTime.Today).DayNumber;
            return daysUntilExpiry >= 0 && daysUntilExpiry <= days;
        }

        // Abstract method: each child class MUST implement its own AddToCart() rules (Polymorphism)
        public abstract string AddToCart();
    }
}