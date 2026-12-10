using System;
using System.Collections.Generic;
using System.Linq;
using MediCartApp.Exceptions;

namespace MediCartApp.Entity
{
    public class Order
    {
        private int _orderID;
        private Customer? _customer;         // Composition: Order belongs to a Customer
        private DateTime _orderDate = DateTime.Now;
        private Prescription? _prescription; // Composition: Optional Prescription attached to the Order
        private List<Medicine> _items = new(); // Composition: List of Medicines inside the Order
        private string _status = "Placed";   // Default status matches SQL table default
        private decimal _totalAmount;

        public int OrderID { get => _orderID; set => _orderID = value; }
        public Customer? Customer { get => _customer; set => _customer = value; }
        public DateTime OrderDate { get => _orderDate; set => _orderDate = value; }
        public Prescription? Prescription { get => _prescription; set => _prescription = value; }
        public List<Medicine> Items { get => _items; set => _items = value ?? new List<Medicine>(); }
        public string Status { get => _status; set => _status = value; }

        public decimal TotalAmount
        {
            // If _totalAmount wasn't manually set, automatically sum the prices of all items
            get => _totalAmount > 0 ? _totalAmount : _items.Sum(i => i.Price);
            set
            {
                if (value < 0)
                    throw new ArgumentOutOfRangeException(nameof(value), "Order total cannot be negative.");
                _totalAmount = value;
            }
        }

        public Order() { }

        public Order(int orderId, Customer? customer, List<Medicine>? items = null, Prescription? prescription = null, string status = "Placed")
        {
            _orderID = orderId;
            _customer = customer;
            _items = items ?? new List<Medicine>();
            _prescription = prescription;
            _status = status;
            _totalAmount = _items.Sum(i => i.Price);
        }

        // Domain method: puts the order on hold while waiting for pharmacist verification
        public void HoldForVerification()
        {
            _status = "On Hold";
        }

        // Domain method: validates all items and enforces the prescription hold rule before shipping
        public void Checkout()
        {
            if (_items.Count == 0)
                throw new InvalidOperationException("An order must contain at least one item before checkout.");

            foreach (var item in _items)
            {
                // Rule 1: Expired medicines can never be shipped
                if (item.IsExpired())
                    throw new ExpiredMedicineException($"Order #{_orderID} contains expired medicine '{item.Name}'.");

                // Rule 2: If ANY item is a PrescriptionMedicine, an Approved prescription is mandatory
                if (item is PrescriptionMedicine)
                {
                    if (_prescription == null ||
                        !string.Equals(_prescription.Status, "Approved", StringComparison.OrdinalIgnoreCase) ||
                        _prescription.Customer?.CustomerID != _customer?.CustomerID)
                    {
                        HoldForVerification(); // Automatically switch status to "On Hold"
                        throw new PrescriptionRequiredException(
                            $"Order #{_orderID} placed ON HOLD: '{item.Name}' requires an approved prescription before shipping.");
                    }
                }
            }

            // All checks passed—order is cleared to ship
            _status = "Shipped";
        }
    }
}