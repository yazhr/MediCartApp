using System.Collections.Generic;
using MediCartApp.Entity;

namespace MediCartApp.Service
{
    // Service contract for Prescription CRUD and pharmacist verification workflow
    public interface IPrescriptionService
    {
        Prescription? GetPrescriptionById(int prescriptionId);
        List<Prescription> GetAllPrescriptions();
        bool AddPrescription(Prescription prescriptionData);
        bool UpdatePrescription(Prescription prescriptionData);
        bool DeletePrescription(int prescriptionId);

        // Domain operation: approves or rejects a prescription (throws PrescriptionAlreadyVerifiedException)
        Prescription Verify(int prescriptionId, int pharmacistId, bool isApproved);
    }
}