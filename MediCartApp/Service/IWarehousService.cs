using System.Collections.Generic;
using MediCartApp.Entity;

namespace MediCartApp.Service
{
    // Named 'IWarehousService' to match the 'Warehous' table and Section 4.2 specification
    public interface IWarehousService
    {
        Warehouse? GetWarehousById(int warehousId);
        List<Warehouse> GetAllWarehouses();
        bool AddWarehous(Warehouse warehousData);
        bool UpdateWarehous(Warehouse warehousData);
        bool DeleteWarehous(int warehousId);

        // Domain & capacity operations (throws InsufficientStockException / WarehouseCapacityException)
        void ReserveStock(int warehousId, Medicine medicine, int quantity);
        void ReleaseStock(int warehousId, Medicine medicine, int quantity);
        void Restock(int warehousId, int medicineId, int quantity, int maxCapacity = 500);
    }
}