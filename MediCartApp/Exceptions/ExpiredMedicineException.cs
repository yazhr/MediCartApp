using System;

namespace MediCartApp.Exceptions
{
    // Thrown when someone attempts to add an expired medicine to a cart or ship it in an order
    public class ExpiredMedicineException : Exception
    {
        public ExpiredMedicineException() : base("Medicine has expired and cannot be added or shipped.") { }
        public ExpiredMedicineException(string message) : base(message) { }
        public ExpiredMedicineException(string message, Exception innerException) : base(message, innerException) { }
    }
}