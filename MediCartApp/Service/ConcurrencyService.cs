using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using MediCartApp.Entity;

namespace MediCartApp.Service
{
    // Demonstrates running independent I/O-bound pharmacy operations concurrently using C# Tasks
    public class ConcurrencyService
    {
        // Scenario 1: Parallel warehouse stock lookup for every item in a multi-item order
        public async Task RunParallelWarehouseStockLookupAsync(Order order, List<Stock> allStock)
        {
            Console.WriteLine("\n[Scenario 1: Parallel Warehouse Stock Lookup]");
            DateTime start = DateTime.Now;
            var sw = Stopwatch.StartNew();
            Console.WriteLine($"Start Timestamp : {start:yyyy-MM-dd HH:mm:ss.fff}");

            // Launch one concurrent Task per medicine in the order
            var lookupTasks = order.Items.Select(async item =>
            {
                await Task.Delay(80); // Simulates network/database I/O latency per warehouse query
                int available = allStock
                    .Where(s => s.MedicineID == item.MedicineID)
                    .Sum(s => s.QuantityAvailable);

                return $"  -> Checked '{item.Name}' (ID: {item.MedicineID}) across warehouses: {available} units available";
            });

            // Wait for all parallel lookups to finish simultaneously
            string[] results = await Task.WhenAll(lookupTasks);
            foreach (var line in results)
                Console.WriteLine(line);

            sw.Stop();
            Console.WriteLine($"End Timestamp   : {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} (Elapsed: {sw.ElapsedMilliseconds} ms)");
        }

        // Scenario 2: Bulk expiry sweep across the medicine catalog concurrently
        public async Task RunBulkExpirySweepAsync(List<Medicine> catalog, int daysThreshold = 30)
        {
            Console.WriteLine("\n[Scenario 2: Bulk Expiry Sweep Across Catalog]");
            DateTime start = DateTime.Now;
            var sw = Stopwatch.StartNew();
            Console.WriteLine($"Start Timestamp : {start:yyyy-MM-dd HH:mm:ss.fff}");

            var sweepTasks = catalog.Select(async med =>
            {
                await Task.Delay(50); // Simulates scanning warehouse shelf batch data
                string status = med.IsExpired() ? "EXPIRED"
                              : med.IsNearExpiry(daysThreshold) ? "NEAR EXPIRY"
                              : "OK";
                return $"  -> {med.Name} (Exp: {med.ExpiryDate}): {status}";
            });

            string[] results = await Task.WhenAll(sweepTasks);
            foreach (var line in results)
                Console.WriteLine(line);

            sw.Stop();
            Console.WriteLine($"End Timestamp   : {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} (Elapsed: {sw.ElapsedMilliseconds} ms)");
        }

        // Scenario 3: Prescription verification queue processed concurrently by reviewer threads
        public async Task RunPrescriptionVerificationQueueAsync(List<Prescription> pendingPrescriptions)
        {
            Console.WriteLine("\n[Scenario 3: Parallel Prescription Verification Queue]");
            DateTime start = DateTime.Now;
            var sw = Stopwatch.StartNew();
            Console.WriteLine($"Start Timestamp : {start:yyyy-MM-dd HH:mm:ss.fff}");

            var reviewTasks = pendingPrescriptions
                .Where(p => p.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                .Select(async (rx, index) =>
                {
                    await Task.Delay(90); // Simulates pharmacist document verification I/O
                    int reviewerId = 201 + index;
                    rx.Approve(reviewerId);
                    return $"  -> Prescription #{rx.PrescriptionID} reviewed & Approved by Pharmacist #{reviewerId}";
                });

            string[] results = await Task.WhenAll(reviewTasks);
            foreach (var line in results)
                Console.WriteLine(line);

            sw.Stop();
            Console.WriteLine($"End Timestamp   : {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} (Elapsed: {sw.ElapsedMilliseconds} ms)");
        }

        // Scenario 4: Operations dashboard load (4 independent queries executed concurrently)
        public async Task RunDashboardLoadAsync(
            List<Medicine> medicines,
            List<Stock> stock,
            List<Prescription> prescriptions,
            List<Order> orders)
        {
            Console.WriteLine("\n[Scenario 4: Parallel Operations Dashboard Load]");
            DateTime start = DateTime.Now;
            var sw = Stopwatch.StartNew();
            Console.WriteLine($"Start Timestamp : {start:yyyy-MM-dd HH:mm:ss.fff}");

            var reportGen = new ReportGenerator();

            // Run all 4 dashboard widgets concurrently
            var lowStockTask = Task.Run(async () =>
            {
                await Task.Delay(75);
                return reportGen.GetLowStockMedicines(stock, 20).Count;
            });

            var nearExpiryTask = Task.Run(async () =>
            {
                await Task.Delay(75);
                return reportGen.GetMedicinesNearExpiry(medicines, 60).Count;
            });

            var pendingRxTask = Task.Run(async () =>
            {
                await Task.Delay(75);
                return reportGen.GetPendingPrescriptions(prescriptions).Count;
            });

            var todaysOrdersTask = Task.Run(async () =>
            {
                await Task.Delay(75);
                return orders.Count(o => o.OrderDate.Date == DateTime.Today);
            });

            await Task.WhenAll(lowStockTask, nearExpiryTask, pendingRxTask, todaysOrdersTask);

            Console.WriteLine($"  -> Low Stock Items (<20)   : {lowStockTask.Result}");
            Console.WriteLine($"  -> Near-Expiry Items (60d) : {nearExpiryTask.Result}");
            Console.WriteLine($"  -> Pending Prescriptions   : {pendingRxTask.Result}");
            Console.WriteLine($"  -> Today's Orders          : {todaysOrdersTask.Result}");

            sw.Stop();
            Console.WriteLine($"End Timestamp   : {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} (Elapsed: {sw.ElapsedMilliseconds} ms)");
        }
    }
}