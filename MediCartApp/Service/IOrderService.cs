using System.Collections.Generic;
using MediCartApp.Entity;

namespace MediCartApp.Service
{
    // Service contract for Order CRUD, cart item validation, and checkout workflow
    public interface IOrderService
    {
        Order? GetOrderById(int orderId);
        List<Order> GetAllOrders();
        bool AddOrder(Order orderData);
        bool UpdateOrder(Order orderData);
        bool DeleteOrder(int orderId);

        // Domain operations: validates expiry before adding item & enforces prescription hold on checkout
        void AddItem(Order order, Medicine medicine);
        void Checkout(Order order);
    }
}