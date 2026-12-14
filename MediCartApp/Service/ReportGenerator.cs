using System;
using System.Collections.Generic;
using System.Linq;
using MediCartApp.Entity;

namespace MediCartApp.Service
{
    // Generates analytics reports from already-loaded collections using LINQ.
    // Every method safely handles null or empty input lists without throwing exceptions.
    public class ReportGenerator
    {
        // 1. Returns medicines whose ExpiryDate falls within 'daysThreshold' days from today
        public List<Medicine> GetMedicinesNearExpiry(List<Medicine>? medicines, int daysThreshold)
        {
            if (medicines == null || medicines.Count == 0)
                return new List<Medicine>();

            return medicines
                .Where(m => m.IsNearExpiry(daysThreshold))
                .OrderBy(m => m.ExpiryDate)
                .ToList();
        }

        // 2. Returns stock records where QuantityAvailable is strictly below 'threshold'
        public List<Stock> GetLowStockMedicines(List<Stock>? stock, int threshold)
        {
            if (stock == null || stock.Count == 0)
                return new List<Stock>();

            return stock
                .Where(s => s.QuantityAvailable < threshold)
                .OrderBy(s => s.QuantityAvailable)
                .ToList();
        }

        // 3. Groups ordered medicine items by MedicineID/Name, sums count, and returns the top N best sellers
        public List<(string MedicineName, int TotalQuantity)> GetTopSellingMedicines(List<Medicine>? items, int topN)
        {
            if (items == null || items.Count == 0 || topN <= 0)
                return new List<(string MedicineName, int TotalQuantity)>();

            return items
                .GroupBy(m => m.MedicineID)
                .Select(group => (MedicineName: group.First().Name, TotalQuantity: group.Count()))
                .OrderByDescending(x => x.TotalQuantity)
                .Take(topN)
                .ToList();
        }

        // 4. Filters prescriptions with status "Pending", sorted ascending by PrescriptionID / upload order
        public List<Prescription> GetPendingPrescriptions(List<Prescription>? prescriptions)
        {
            if (prescriptions == null || prescriptions.Count == 0)
                return new List<Prescription>();

            return prescriptions
                .Where(p => string.Equals(p.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => p.PrescriptionID)
                .ToList();
        }

        // 5. Groups orders by fulfilling WarehouseID and Year-Month, summing TotalAmount
        public Dictionary<string, decimal> GetMonthlyRevenueByWarehouse(List<Order>? orders)
        {
            if (orders == null || orders.Count == 0)
                return new Dictionary<string, decimal>();

            return orders
                .GroupBy(o =>
                {
                    int warehouseId = o.Items.FirstOrDefault()?.WarehouseID ?? 0;
                    string monthKey = o.OrderDate.ToString("yyyy-MM");
                    return $"Warehouse-{warehouseId} ({monthKey})";
                })
                .ToDictionary(
                    group => group.Key,
                    group => group.Sum(o => o.TotalAmount)
                );
        }

        // 6. Groups orders by Customer and returns those who placed MORE than 'minOrders'
        public List<(Customer Customer, int OrderCount)> GetFrequentCustomers(List<Order>? orders, int minOrders)
        {
            if (orders == null || orders.Count == 0)
                return new List<(Customer Customer, int OrderCount)>();

            if (minOrders < 0)
                throw new ArgumentOutOfRangeException(nameof(minOrders), "Minimum order count cannot be negative.");

            return orders
                .Where(o => o.Customer != null)
                .GroupBy(o => o.Customer!.CustomerID)
                .Where(group => group.Count() > minOrders)
                .Select(group => (Customer: group.First().Customer!, OrderCount: group.Count()))
                .OrderByDescending(x => x.OrderCount)
                .ToList();
        }
    }
}