using System.Collections.Generic;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    // Service contract for Customer CRUD operations and prescription uploads
    public interface ICustomerService
    {
        Customer? GetCustomerById(int customerId);
        List<Customer> GetAllCustomers();
        bool AddCustomer(Customer customerData);
        bool UpdateCustomer(Customer customerData);
        bool DeleteCustomer(int customerId);
        bool UploadPrescription(int customerId, Prescription prescription);
    }
}