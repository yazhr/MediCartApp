using System.Collections.Generic;
using System.Linq;
using MediCartApp.Exceptions;

namespace MediCartApp.Entity
{
    public class Warehouse
    {
        private int _warehouseID;
        private string _warehouseName = string.Empty;
        private string _city = string.Empty;
        private List<Stock> _stock = new(); // Composition: a Warehouse holds a list of Stock records

        public int WarehouseID { get => _warehouseID; set => _warehouseID = value; }
        public string WarehouseName { get => _warehouseName; set => _warehouseName = value; }
        public string City { get => _city; set => _city = value; }
        public List<Stock> Stock { get => _stock; set => _stock = value ?? new List<Stock>(); }

        public Warehouse() { }

        public Warehouse(int warehouseId, string warehouseName, string city = "")
        {
            _warehouseID = warehouseId;
            _warehouseName = warehouseName;
            _city = city;
        }

        // Domain method: deducts stock for an order if enough units exist; throws exception otherwise
        public static void EnsureCapacity(long currentQuantity, int addedQuantity, int maxCapacity)
        {
            if (currentQuantity < 0 || addedQuantity <= 0 || maxCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(addedQuantity), "Current quantity cannot be negative, and added quantity and capacity must be positive.");

            if (currentQuantity + addedQuantity > maxCapacity)
                throw new WarehouseCapacityException($"Restocking {addedQuantity} units exceeds warehouse capacity of {maxCapacity}.");
        }

        public void ReserveStock(Medicine m, int qty)
        {
            ArgumentNullException.ThrowIfNull(m);
            if (qty <= 0)
                throw new ArgumentOutOfRangeException(nameof(qty), "Quantity must be positive.");

            // Find the stock entry matching the given MedicineID
            var stockItem = _stock.FirstOrDefault(s => s.MedicineID == m.MedicineID);
            int available = stockItem?.QuantityAvailable ?? 0;

            // Business rule: stock quantity can never drop below zero
            if (stockItem == null || available < qty)
            {
                throw new InsufficientStockException(
                    $"Cannot reserve {qty} units of '{m.Name}' at '{_warehouseName}'. Available: {available}.");
            }

            stockItem.QuantityAvailable -= qty;
        }

        // Domain method: adds/restores stock back into the warehouse
        public void ReleaseStock(Medicine m, int qty)
        {
            ArgumentNullException.ThrowIfNull(m);
            if (qty <= 0)
                throw new ArgumentOutOfRangeException(nameof(qty), "Quantity must be positive.");

            var stockItem = _stock.FirstOrDefault(s => s.MedicineID == m.MedicineID);
            if (stockItem != null)
            {
                stockItem.QuantityAvailable += qty;
            }
            else
            {
                // If this medicine wasn't stocked here yet, create a new Stock entry
                _stock.Add(new Stock(0, m.MedicineID, _warehouseID, qty));
            }
        }
    }
}