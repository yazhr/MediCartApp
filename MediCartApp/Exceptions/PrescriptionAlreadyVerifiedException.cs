using System;

namespace MediCartApp.Exceptions
{
    // Thrown when someone tries to approve or reject a prescription that has already been processed
    public class PrescriptionAlreadyVerifiedException : Exception
    {
        public PrescriptionAlreadyVerifiedException() : base("This prescription has already been verified.") { }
        public PrescriptionAlreadyVerifiedException(string message) : base(message) { }
        public PrescriptionAlreadyVerifiedException(string message, Exception innerException) : base(message, innerException) { }
    }
}