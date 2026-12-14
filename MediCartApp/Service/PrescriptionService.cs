using System;
using System.Collections.Generic;
using MediCartApp.Entity;
using MediCartApp.Exceptions;
using MediCartApp.Dao;

namespace MediCartApp.Service
{
    public class PrescriptionService : IPrescriptionService
    {
        private readonly PrescriptionDao _prescriptionDao;

        public PrescriptionService(PrescriptionDao prescriptionDao) => _prescriptionDao = prescriptionDao;

        public Prescription? GetPrescriptionById(int prescriptionId) => _prescriptionDao.GetById(prescriptionId);

        public List<Prescription> GetAllPrescriptions() => _prescriptionDao.GetAll();

        public bool AddPrescription(Prescription prescriptionData)
        {
            ArgumentNullException.ThrowIfNull(prescriptionData);
            if (prescriptionData.Customer == null || prescriptionData.Customer.CustomerID <= 0 || string.IsNullOrWhiteSpace(prescriptionData.DocumentPath))
                throw new ArgumentException("A customer and prescription document path are required.", nameof(prescriptionData));

            int? prescriptionId = _prescriptionDao.Add(prescriptionData);
            if (!prescriptionId.HasValue)
                return false;

            prescriptionData.PrescriptionID = prescriptionId.Value;
            prescriptionData.Status = "Pending";
            prescriptionData.VerifiedBy = null;
            prescriptionData.VerifiedOn = null;
            return true;
        }

        public bool UpdatePrescription(Prescription prescriptionData)
        {
            ArgumentNullException.ThrowIfNull(prescriptionData);
            if (prescriptionData.PrescriptionID <= 0 || string.IsNullOrWhiteSpace(prescriptionData.DocumentPath))
                throw new ArgumentException("A valid prescription ID and document path are required.", nameof(prescriptionData));

            return _prescriptionDao.Update(prescriptionData);
        }

        public bool DeletePrescription(int prescriptionId) => _prescriptionDao.Delete(prescriptionId);

        public Prescription Verify(int prescriptionId, int pharmacistId, bool isApproved)
        {
            var prescription = GetPrescriptionById(prescriptionId)
                ?? throw new PrescriptionRequiredException($"Prescription #{prescriptionId} not found.");

            if (isApproved)
                prescription.Approve(pharmacistId);
            else
                prescription.Reject(pharmacistId);

            if (!_prescriptionDao.SaveVerification(prescription))
            {
                var current = GetPrescriptionById(prescriptionId);
                throw new PrescriptionAlreadyVerifiedException($"Prescription #{prescriptionId} is already '{current?.Status ?? "unavailable"}'.");
            }

            return prescription;
        }
    }
}
