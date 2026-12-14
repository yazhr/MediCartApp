using MediCartApp.Entity;

namespace MediCartApp.Dao
{
    public interface IOrderRepository
    {
        bool SaveOrder(Order orderData);
    }
}
