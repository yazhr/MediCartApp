using System;

namespace MediCartApp.Exceptions
{
    // Thrown when an order tries to reserve more units than a warehouse currently has in stock
    public class InsufficientStockException : Exception
    {
        public InsufficientStockException() : base("Insufficient stock available in the warehouse.") { }
        public InsufficientStockException(string message) : base(message) { }
        public InsufficientStockException(string message, Exception innerException) : base(message, innerException) { }
    }
}