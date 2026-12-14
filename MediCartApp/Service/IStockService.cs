using System.Collections.Generic;
using MediCartApp.Entity;

namespace MediCartApp.Service
{
    // Service contract for warehouse inventory (Stock) CRUD operations
    public interface IStockService
    {
        Stock? GetStockById(int stockId);
        List<Stock> GetAllStocks();
        bool AddStock(Stock stockData);
        bool UpdateStock(Stock stockData);
        bool DeleteStock(int stockId);
    }
}