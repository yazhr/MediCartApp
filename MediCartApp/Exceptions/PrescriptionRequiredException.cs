using System;

namespace MediCartApp.Exceptions
{
    // Thrown when a PrescriptionMedicine is added to a cart or checked out without an Approved prescription
    public class PrescriptionRequiredException : Exception
    {
        public PrescriptionRequiredException() : base("An approved prescription is required for this medicine.") { }
        public PrescriptionRequiredException(string message) : base(message) { }
        public PrescriptionRequiredException(string message, Exception innerException) : base(message, innerException) { }
    }
}