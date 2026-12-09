using System;

namespace MediCartApp.Exceptions
{
    // Thrown when looking up an OrderID that does not exist in the system/database
    public class OrderNotFoundException : Exception
    {
        public OrderNotFoundException() : base("The requested order was not found.") { }
        public OrderNotFoundException(string message) : base(message) { }
        public OrderNotFoundException(string message, Exception innerException) : base(message, innerException) { }
    }
}