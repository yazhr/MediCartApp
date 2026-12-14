using System;
using System.Collections.Generic;
using MediCartApp.Entity;
using MediCartApp.Dao;

namespace MediCartApp.Service
{
    public class StockService : IStockService
    {
        private readonly StockDao _stockDao;

        public StockService(StockDao stockDao) => _stockDao = stockDao;

        public Stock? GetStockById(int stockId) => _stockDao.GetById(stockId);

        public List<Stock> GetAllStocks() => _stockDao.GetAll();

        public bool AddStock(Stock stockData)
        {
            ArgumentNullException.ThrowIfNull(stockData);
            if (stockData.MedicineID <= 0 || stockData.WarehouseID <= 0 || stockData.QuantityAvailable < 0)
                throw new ArgumentOutOfRangeException(nameof(stockData), "Medicine, warehouse, and non-negative quantity are required.");

            int? stockId = _stockDao.Add(stockData);
            if (!stockId.HasValue)
                return false;
            stockData.StockID = stockId.Value;
            return true;
        }

        public bool UpdateStock(Stock stockData)
        {
            ArgumentNullException.ThrowIfNull(stockData);
            if (stockData.StockID <= 0 || stockData.MedicineID <= 0 || stockData.WarehouseID <= 0 || stockData.QuantityAvailable < 0)
                throw new ArgumentOutOfRangeException(nameof(stockData), "Stock, medicine, and warehouse IDs must be positive and quantity non-negative.");

            return _stockDao.Update(stockData);
        }

        public bool DeleteStock(int stockId) => _stockDao.Delete(stockId);
    }
}
