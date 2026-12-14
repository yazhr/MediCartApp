using System;
using System.Collections.Generic;
using MediCartApp.Entity;
using MediCartApp.Dao;

namespace MediCartApp.Service
{
    public class CustomerService : ICustomerService
    {
        private readonly CustomerDao _customerDao;

        public CustomerService(CustomerDao customerDao) => _customerDao = customerDao;

        public Customer? GetCustomerById(int customerId) => _customerDao.GetById(customerId);

        public List<Customer> GetAllCustomers() => _customerDao.GetAll();

        public bool AddCustomer(Customer customerData) => _customerDao.Add(customerData);

        public bool UpdateCustomer(Customer customerData) => _customerDao.Update(customerData);

        public bool DeleteCustomer(int customerId)
        {
            if (customerId <= 0)
                throw new ArgumentOutOfRangeException(nameof(customerId), "Customer ID must be positive.");

            return _customerDao.Delete(customerId);
        }

        public bool UploadPrescription(int customerId, Prescription prescription)
        {
            return _customerDao.UploadPrescription(customerId, prescription);
        }
    }
}
