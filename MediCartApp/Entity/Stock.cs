using System;

namespace MediCartApp.Entity
{
    public class Stock
    {
        private int _stockID;
        private int _medicineID;
        private int _warehouseID;
        private int _quantityAvailable;

        public int StockID { get => _stockID; set => _stockID = value; }
        public int MedicineID { get => _medicineID; set => _medicineID = value; }
        public int WarehouseID { get => _warehouseID; set => _warehouseID = value; }

        public int QuantityAvailable
        {
            get => _quantityAvailable;
            set
            {
                // Encapsulation rule: stock quantity can never drop below zero
                if (value < 0)
                    throw new ArgumentException("Stock quantity cannot be negative.");
                _quantityAvailable = value;
            }
        }

        public Stock() { }

        public Stock(int stockId, int medicineId, int warehouseId, int quantityAvailable)
        {
            _stockID = stockId;
            _medicineID = medicineId;
            _warehouseID = warehouseId;
            QuantityAvailable = quantityAvailable; // Uses property setter so negative check runs
        }
    }
}