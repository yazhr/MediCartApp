using System.Collections.Generic;

namespace MediCartApp.Entity
{
    public class Customer
    {
        // Private backing fields matching the dbo.Customer table + domain relationships
        private int _customerID;
        private string _firstName = string.Empty;
        private string _lastName = string.Empty;
        private string _email = string.Empty;
        private string _address = string.Empty;

        // Composition: a Customer "has-many" Orders and Prescriptions
        private List<Order> _orders = new();
        private List<Prescription> _prescriptions = new();

        public int CustomerID { get => _customerID; set => _customerID = value; }
        public string FirstName { get => _firstName; set => _firstName = value; }
        public string LastName { get => _lastName; set => _lastName = value; }
        public string Email { get => _email; set => _email = value; }
        public string Address { get => _address; set => _address = value; }
        public List<Order> Orders { get => _orders; set => _orders = value ?? new List<Order>(); }
        public List<Prescription> Prescriptions { get => _prescriptions; set => _prescriptions = value ?? new List<Prescription>(); }

        // Default constructor
        public Customer() { }

        // Parameterized constructor
        public Customer(int customerId, string firstName, string lastName, string email, string address)
        {
            _customerID = customerId;
            _firstName = firstName;
            _lastName = lastName;
            _email = email;
            _address = address;
        }

        // Domain method: links the prescription to this customer and adds it to their list
        public void UploadPrescription(Prescription prescription)
        {
            prescription.Customer = this;
            _prescriptions.Add(prescription);
        }
    }
}