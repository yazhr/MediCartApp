using System.Collections.Generic;
using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    public interface IOrderDao : IOrderRepository
    {
        Order? GetById(int orderId);
        List<Order> GetAll();
        bool Update(Order order);
        bool Delete(int orderId);
        OrderCheckoutResult Checkout(Order order);
    }

    public sealed record OrderCheckoutResult(int? InsufficientMedicineId, int WarehouseId, int RequestedQuantity, long AvailableQuantity, bool OrderUpdated);
}
