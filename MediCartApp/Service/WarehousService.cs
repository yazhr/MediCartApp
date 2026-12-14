using System;
using System.Collections.Generic;
using MediCartApp.Entity;
using MediCartApp.Exceptions;
using MediCartApp.Dao;

namespace MediCartApp.Service
{
    public class WarehousService : IWarehousService
    {
        private readonly WarehouseDao _warehouseDao;

        public WarehousService(WarehouseDao warehouseDao) => _warehouseDao = warehouseDao;

        public Warehouse? GetWarehousById(int warehousId) => _warehouseDao.GetById(warehousId);

        public List<Warehouse> GetAllWarehouses() => _warehouseDao.GetAll();

        public bool AddWarehous(Warehouse warehousData)
        {
            ArgumentNullException.ThrowIfNull(warehousData);
            if (string.IsNullOrWhiteSpace(warehousData.WarehouseName) || string.IsNullOrWhiteSpace(warehousData.City))
                throw new ArgumentException("Warehouse name and city are required.", nameof(warehousData));

            return _warehouseDao.Add(warehousData);
        }

        public bool UpdateWarehous(Warehouse warehousData)
        {
            ArgumentNullException.ThrowIfNull(warehousData);
            if (warehousData.WarehouseID <= 0 || string.IsNullOrWhiteSpace(warehousData.WarehouseName) || string.IsNullOrWhiteSpace(warehousData.City))
                throw new ArgumentException("A valid warehouse ID, name, and city are required.", nameof(warehousData));

            return _warehouseDao.Update(warehousData);
        }

        public bool DeleteWarehous(int warehousId) => _warehouseDao.Delete(warehousId);

        public void ReserveStock(int warehousId, Medicine medicine, int quantity)
        {
            ArgumentNullException.ThrowIfNull(medicine);
            if (warehousId <= 0 || medicine.MedicineID <= 0 || quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Warehouse ID, medicine ID, and quantity must be positive.");
            if (medicine.IsExpired())
                throw new ExpiredMedicineException($"Cannot reserve expired medicine '{medicine.Name}'.");

            long available = _warehouseDao.ReserveStock(warehousId, medicine.MedicineID, quantity);
            if (available < quantity)
                throw new InsufficientStockException($"Requested {quantity} units of '{medicine.Name}', but only {available} available.");
        }

        public void ReleaseStock(int warehousId, Medicine medicine, int quantity)
        {
            ArgumentNullException.ThrowIfNull(medicine);
            if (warehousId <= 0 || medicine.MedicineID <= 0 || quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Warehouse ID, medicine ID, and quantity must be positive.");

            if (!_warehouseDao.ReleaseStock(warehousId, medicine.MedicineID, quantity))
                throw new InvalidOperationException("No stock record exists for this medicine and warehouse.");
        }

        public void Restock(int warehousId, int medicineId, int quantity, int maxCapacity = 500)
        {
            if (warehousId <= 0 || medicineId <= 0 || quantity <= 0 || maxCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "IDs, quantity, and capacity must be positive.");

            var result = _warehouseDao.Restock(warehousId, medicineId, quantity, maxCapacity);
            Warehouse.EnsureCapacity(result.CurrentTotal, quantity, maxCapacity);
            if (!result.HasStockRecord)
                throw new InvalidOperationException("No stock record exists for this medicine and warehouse.");
        }
    }
}
