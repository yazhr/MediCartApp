using System;

namespace MediCartApp.Exceptions
{
    // Thrown when someone tries to create or update a Medicine with a negative price or blank name
    public class InvalidMedicineDataException : Exception
    {
        public InvalidMedicineDataException() : base("Invalid medicine data provided.") { }
        public InvalidMedicineDataException(string message) : base(message) { }
        public InvalidMedicineDataException(string message, Exception innerException) : base(message, innerException) { }
    }
}