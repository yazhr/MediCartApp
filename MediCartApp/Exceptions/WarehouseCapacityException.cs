using System;

namespace MediCartApp.Exceptions
{
    // Thrown when restocking exceeds a warehouse's maximum storage capacity for an item
    public class WarehouseCapacityException : Exception
    {
        public WarehouseCapacityException() : base("Stock addition exceeds the warehouse's maximum capacity.") { }
        public WarehouseCapacityException(string message) : base(message) { }
        public WarehouseCapacityException(string message, Exception innerException) : base(message, innerException) { }
    }
}