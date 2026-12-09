using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MediCartApp.Dao;
using MediCartApp.Entity;
using MediCartApp.Exceptions;
using MediCartApp.Util;

namespace MediCartApp.Main
{
    public class MainModule
    {
        public static async Task Main(string[] args)
        {
            Console.Title = "MediCart - Online Pharmacy System";

            var dbContext = new DatabaseContext();
            ICustomerService customerService = new CustomerService(dbContext);
            IMedicineService medicineService = new MedicineService(dbContext);
            IWarehousService warehousService = new WarehousService(dbContext);
            IStockService stockService = new StockService(dbContext);
            IPrescriptionService prescriptionService = new PrescriptionService(dbContext);
            IOrderService orderService = new OrderService(dbContext);
            var reportGenerator = new ReportGenerator();
            var concurrencyService = new ConcurrencyService();

            bool exit = false;

            while (!exit)
            {
                Console.WriteLine("\n=============================================");
                Console.WriteLine("      MEDICART ONLINE PHARMACY SYSTEM        ");
                Console.WriteLine("=============================================");
                Console.WriteLine("1. Manage Customers (Add / View / Update / Delete)");
                Console.WriteLine("2. Manage Medicines (Add / View / Update / Delete)");
                Console.WriteLine("3. Manage Warehouses & Stock (Reserve / Release / Restock)");
                Console.WriteLine("4. Upload Prescription");
                Console.WriteLine("5. Pharmacist: Verify Pending Prescriptions");
                Console.WriteLine("6. Create Order & Add Medicines");
                Console.WriteLine("7. Checkout Order");
                Console.WriteLine("8. View Reports (Low Stock / Near Expiry / Top Selling / Revenue)");
                Console.WriteLine("9. Run Concurrency Operations Demo");
                Console.WriteLine("0. Exit");
                Console.Write("Select an option (0-9): ");

                string? choice = Console.ReadLine();

                try
                {
                    switch (choice)
                    {
                        case "1":
                            HandleCustomersMenu(customerService);
                            break;
                        case "2":
                            HandleMedicinesMenu(medicineService);
                            break;
                        case "3":
                            HandleWarehouseAndStockMenu(warehousService, stockService, medicineService);
                            break;
                        case "4":
                            HandleUploadPrescription(customerService);
                            break;
                        case "5":
                            HandleVerifyPrescription(prescriptionService);
                            break;
                        case "6":
                            HandleCreateOrderAndAddItems(customerService, medicineService, orderService);
                            break;
                        case "7":
                            HandleCheckoutOrder(orderService);
                            break;
                        case "8":
                            HandleReportsMenu(medicineService, stockService, prescriptionService, orderService, reportGenerator);
                            break;
                        case "9":
                            await HandleConcurrencyDemo(medicineService, stockService, prescriptionService, orderService, concurrencyService);
                            break;
                        case "0":
                            exit = true;
                            DBConnection.CloseConnection();
                            Console.WriteLine("Database connection closed. Exiting MediCart...");
                            break;
                        default:
                            Console.WriteLine("Invalid selection. Please enter a number between 0 and 9.");
                            break;
                    }
                }
                catch (InvalidMedicineDataException ex)
                {
                    Console.WriteLine($"[Validation Error]: {ex.Message}");
                }
                catch (ExpiredMedicineException ex)
                {
                    Console.WriteLine($"[Expired Medicine]: {ex.Message}");
                }
                catch (PrescriptionRequiredException ex)
                {
                    Console.WriteLine($"[Prescription Required]: {ex.Message}");
                }
                catch (PrescriptionAlreadyVerifiedException ex)
                {
                    Console.WriteLine($"[Verification Error]: {ex.Message}");
                }
                catch (InsufficientStockException ex)
                {
                    Console.WriteLine($"[Stock Error]: {ex.Message}");
                }
                catch (WarehouseCapacityException ex)
                {
                    Console.WriteLine($"[Capacity Error]: {ex.Message}");
                }
                catch (OrderNotFoundException ex)
                {
                    Console.WriteLine($"[Order Error]: {ex.Message}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[System Error]: {ex.Message}");
                }
            }
        }

        private static void HandleCustomersMenu(ICustomerService customerService)
        {
            Console.WriteLine("\n--- Customer Management ---");
            Console.WriteLine("1. View All Customers | 2. Get Customer By ID | 3. Add Customer | 4. Update Customer | 5. Delete Customer");
            Console.Write("Choice: ");
            string? sub = Console.ReadLine();

            switch (sub)
            {
                case "1":
                    foreach (var c in customerService.GetAllCustomers())
                        Console.WriteLine($"ID: {c.CustomerID} | {c.FirstName} {c.LastName} | {c.Email} | {c.Address}");
                    break;
                case "2":
                    int id = ReadInt("Enter Customer ID: ");
                    var cust = customerService.GetCustomerById(id);
                    Console.WriteLine(cust != null
                        ? $"Found: {cust.FirstName} {cust.LastName} ({cust.Email}) - {cust.Address}"
                        : "Customer not found.");
                    break;
                case "3":
                    string fName = ReadString("First Name: ");
                    string lName = ReadString("Last Name: ");
                    string email = ReadString("Email: ");
                    string addr = ReadString("Address: ");
                    Console.WriteLine(customerService.AddCustomer(new Customer(0, fName, lName, email, addr))
                        ? "Customer added successfully." : "Failed to add customer.");
                    break;
                case "4":
                    int upId = ReadInt("Customer ID to update: ");
                    string upFName = ReadString("New First Name: ");
                    string upLName = ReadString("New Last Name: ");
                    string upEmail = ReadString("New Email: ");
                    string upAddr = ReadString("New Address: ");
                    Console.WriteLine(customerService.UpdateCustomer(new Customer(upId, upFName, upLName, upEmail, upAddr))
                        ? "Customer updated successfully." : "Customer not found.");
                    break;
                case "5":
                    int delId = ReadInt("Customer ID to delete: ");
                    Console.WriteLine(customerService.DeleteCustomer(delId)
                        ? "Customer deleted successfully." : "Customer not found.");
                    break;
            }
        }

        private static void HandleMedicinesMenu(IMedicineService medicineService)
        {
            Console.WriteLine("\n--- Medicine Catalog Management ---");
            Console.WriteLine("1. View All Medicines | 2. Get Medicine By ID | 3. Add Medicine | 4. Update Medicine | 5. Delete Medicine");
            Console.Write("Choice: ");
            string? sub = Console.ReadLine();

            switch (sub)
            {
                case "1":
                    foreach (var m in medicineService.GetAllMedicines())
                    {
                        bool isRx = m is PrescriptionMedicine;
                        decimal finalPrice = isRx ? m.Price * 1.12m : m.Price * 1.05m;
                        Console.WriteLine($"ID: {m.MedicineID} | {m.Name} | Base: {m.Price:C} | Final (w/ Tax): {finalPrice:C} | Exp: {m.ExpiryDate} | RxReq: {isRx}");
                    }
                    break;
                case "2":
                    int id = ReadInt("Medicine ID: ");
                    var med = medicineService.GetMedicineById(id);
                    if (med != null)
                    {
                        bool isRx = med is PrescriptionMedicine;
                        decimal finalPrice = isRx ? med.Price * 1.12m : med.Price * 1.05m;
                        Console.WriteLine($"{med.Name} | Final Price: {finalPrice:C} | Expiry: {med.ExpiryDate} | Rx: {isRx}");
                    }
                    else
                    {
                        Console.WriteLine("Medicine not found.");
                    }
                    break;
                case "3":
                    string name = ReadString("Medicine Name: ");
                    decimal price = ReadDecimal("Unit Price: ");
                    DateOnly expiry = ReadDate("Expiry Date (yyyy-MM-dd): ");
                    int whId = ReadInt("Warehouse ID: ");
                    string rxChoice = ReadString("Requires Prescription? (y/n): ");

                    Medicine newMed = rxChoice.Equals("y", StringComparison.OrdinalIgnoreCase)
                        ? new PrescriptionMedicine(0, name, price, expiry, whId)
                        : new OverTheCounterMedicine(0, name, price, expiry, whId);

                    Console.WriteLine(medicineService.AddMedicine(newMed) ? "Medicine added." : "Failed to add medicine.");
                    break;
                case "4":
                    int upId = ReadInt("Medicine ID to update: ");
                    string upName = ReadString("New Name: ");
                    decimal upPrice = ReadDecimal("New Unit Price: ");
                    DateOnly upExp = ReadDate("New Expiry Date (yyyy-MM-dd): ");
                    int upWh = ReadInt("Warehouse ID: ");
                    string upRx = ReadString("Requires Prescription? (y/n): ");

                    Medicine upMed = upRx.Equals("y", StringComparison.OrdinalIgnoreCase)
                        ? new PrescriptionMedicine(upId, upName, upPrice, upExp, upWh)
                        : new OverTheCounterMedicine(upId, upName, upPrice, upExp, upWh);

                    Console.WriteLine(medicineService.UpdateMedicine(upMed) ? "Medicine updated." : "Medicine not found.");
                    break;
                case "5":
                    int delId = ReadInt("Medicine ID to delete: ");
                    Console.WriteLine(medicineService.DeleteMedicine(delId) ? "Medicine deleted." : "Medicine not found.");
                    break;
            }
        }

        private static void HandleWarehouseAndStockMenu(IWarehousService warehousService, IStockService stockService, IMedicineService medicineService)
        {
            Console.WriteLine("\n--- Warehouses & Stock ---");
            Console.WriteLine("1. View Warehouses | 2. View All Stock | 3. Reserve Stock | 4. Release Stock | 5. Restock Warehouse");
            Console.Write("Choice: ");
            string? sub = Console.ReadLine();

            switch (sub)
            {
                case "1":
                    foreach (var w in warehousService.GetAllWarehouses())
                        Console.WriteLine($"Warehouse #{w.WarehouseID}");
                    break;
                case "2":
                    foreach (var s in stockService.GetAllStocks())
                        Console.WriteLine($"Stock #{s.StockID} | MedicineID: {s.MedicineID} | WarehouseID: {s.WarehouseID} | Available: {s.QuantityAvailable}");
                    break;
                case "3":
                    int rWh = ReadInt("Warehouse ID: ");
                    int rMedId = ReadInt("Medicine ID: ");
                    int rQty = ReadInt("Quantity to Reserve: ");
                    var rMed = medicineService.GetMedicineById(rMedId) ?? throw new InvalidMedicineDataException("Medicine not found.");
                    warehousService.ReserveStock(rWh, rMed, rQty);
                    Console.WriteLine($"Reserved {rQty} units of {rMed.Name} in Warehouse #{rWh}.");
                    break;
                case "4":
                    int relWh = ReadInt("Warehouse ID: ");
                    int relMedId = ReadInt("Medicine ID: ");
                    int relQty = ReadInt("Quantity to Release: ");
                    var relMed = medicineService.GetMedicineById(relMedId) ?? throw new InvalidMedicineDataException("Medicine not found.");
                    warehousService.ReleaseStock(relWh, relMed, relQty);
                    Console.WriteLine($"Released {relQty} units of {relMed.Name} back to Warehouse #{relWh}.");
                    break;
                case "5":
                    int stWh = ReadInt("Warehouse ID: ");
                    int stMedId = ReadInt("Medicine ID: ");
                    int stQty = ReadInt("Quantity to Restock: ");
                    warehousService.Restock(stWh, stMedId, stQty);
                    Console.WriteLine($"Restocked {stQty} units in Warehouse #{stWh}.");
                    break;
            }
        }

        private static void HandleUploadPrescription(ICustomerService customerService)
        {
            Console.WriteLine("\n--- Upload Prescription ---");
            int custId = ReadInt("Customer ID: ");
            var customer = customerService.GetCustomerById(custId);
            if (customer == null)
            {
                Console.WriteLine("Customer not found.");
                return;
            }

            string docPath = ReadString("Document Path (e.g., Documents/Rx_105.pdf): ");
            var rx = new Prescription(0, customer, docPath, "Pending");

            Console.WriteLine(customerService.UploadPrescription(custId, rx)
                ? "Prescription uploaded with status 'Pending'." : "Failed to upload prescription.");
        }

        private static void HandleVerifyPrescription(IPrescriptionService prescriptionService)
        {
            Console.WriteLine("\n--- Pharmacist: Verify Pending Prescriptions ---");
            var pending = prescriptionService.GetAllPrescriptions()
                .Where(p => p.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (pending.Count == 0)
            {
                Console.WriteLine("No pending prescriptions awaiting review.");
                return;
            }

            foreach (var p in pending)
                Console.WriteLine($"Rx #{p.PrescriptionID} | Customer: {p.Customer?.FirstName ?? "N/A"} | File: {p.DocumentPath} | Status: {p.Status}");

            int rxId = ReadInt("Enter Prescription ID to review: ");
            int pharmacistId = ReadInt("Enter Pharmacist ID: ");
            string decision = ReadString("Approve prescription? (y = Approve / n = Reject): ");
            bool approve = decision.Equals("y", StringComparison.OrdinalIgnoreCase);

            var verified = prescriptionService.Verify(rxId, pharmacistId, approve);
            Console.WriteLine($"Prescription #{verified.PrescriptionID} updated to '{verified.Status}' by Pharmacist #{pharmacistId}.");
        }

        private static void HandleCreateOrderAndAddItems(
            ICustomerService customerService,
            IMedicineService medicineService,
            IOrderService orderService)
        {
            Console.WriteLine("\n--- Create Order & Add Medicines ---");
            int custId = ReadInt("Customer ID: ");
            var customer = customerService.GetCustomerById(custId);
            if (customer == null)
            {
                Console.WriteLine("Customer not found.");
                return;
            }

            var order = new Order(0, customer);

            while (true)
            {
                int medId = ReadInt("Enter Medicine ID to add (0 to finish): ");
                if (medId == 0) break;

                var med = medicineService.GetMedicineById(medId);
                if (med == null)
                {
                    Console.WriteLine("Medicine ID not found.");
                    continue;
                }

                orderService.AddItem(order, med);
                Console.WriteLine($"Added '{med.Name}' | Current Total: {order.TotalAmount:C}");
            }

            if (order.Items.Count == 0)
            {
                Console.WriteLine("Order cancelled (no items added).");
                return;
            }

            bool saved = orderService.AddOrder(order);
            Console.WriteLine(saved
                ? $"Order #{order.OrderID} saved (Status: {order.Status}, Total: {order.TotalAmount:C}). Select Option 7 to Checkout."
                : "Failed to save order.");
        }

        private static void HandleCheckoutOrder(IOrderService orderService)
        {
            Console.WriteLine("\n--- Checkout Order ---");
            int orderId = ReadInt("Enter Order ID to checkout: ");
            var order = orderService.GetOrderById(orderId);
            if (order == null)
                throw new OrderNotFoundException($"Order with ID {orderId} was not found.");

            orderService.Checkout(order);
            orderService.UpdateOrder(order);
            Console.WriteLine($"Order #{order.OrderID} checked out successfully! Status: {order.Status} | Total Paid: {order.TotalAmount:C}");
        }

        private static void HandleReportsMenu(
            IMedicineService medicineService,
            IStockService stockService,
            IPrescriptionService prescriptionService,
            IOrderService orderService,
            ReportGenerator reports)
        {
            Console.WriteLine("\n--- Pharmacy Analytics Reports ---");
            var medicines = medicineService.GetAllMedicines();
            var stocks = stockService.GetAllStocks();
            var prescriptions = prescriptionService.GetAllPrescriptions();
            var orders = orderService.GetAllOrders();

            int days = ReadInt("Near-expiry threshold in days (e.g., 60): ");
            var nearExp = reports.GetMedicinesNearExpiry(medicines, days);
            Console.WriteLine($"\n[1] Medicines Near Expiry (<= {days} days): {nearExp.Count}");
            foreach (var m in nearExp)
                Console.WriteLine($"  - {m.Name} (Expires: {m.ExpiryDate})");

            int stockLimit = ReadInt("Low-stock threshold (e.g., 25): ");
            var lowStock = reports.GetLowStockMedicines(stocks, stockLimit);
            Console.WriteLine($"\n[2] Low Stock Records (< {stockLimit} units): {lowStock.Count}");
            foreach (var s in lowStock)
                Console.WriteLine($"  - Medicine #{s.MedicineID} in Warehouse #{s.WarehouseID}: {s.QuantityAvailable} left");

            var allOrderedItems = orders.SelectMany(o => o.Items).ToList();
            Console.WriteLine("\n[3] Top 5 Selling Medicines:");
            foreach (var top in reports.GetTopSellingMedicines(allOrderedItems, 5))
                Console.WriteLine($"  - {top.MedicineName}: {top.TotalQuantity} units sold");

            var pendingRx = reports.GetPendingPrescriptions(prescriptions);
            Console.WriteLine($"\n[4] Pending Prescriptions: {pendingRx.Count}");
            foreach (var p in pendingRx)
                Console.WriteLine($"  - Rx #{p.PrescriptionID} (Customer #{p.Customer?.CustomerID})");

            Console.WriteLine("\n[5] Monthly Revenue by Warehouse:");
            foreach (var kv in reports.GetMonthlyRevenueByWarehouse(orders))
                Console.WriteLine($"  - {kv.Key}: {kv.Value:C}");

            Console.WriteLine("\n[6] Frequent Customers (> 1 order):");
            foreach (var fc in reports.GetFrequentCustomers(orders, 1))
                Console.WriteLine($"  - {fc.Customer.FirstName} {fc.Customer.LastName}: {fc.OrderCount} orders");
        }

        private static async Task HandleConcurrencyDemo(
            IMedicineService medicineService,
            IStockService stockService,
            IPrescriptionService prescriptionService,
            IOrderService orderService,
            ConcurrencyService concurrency)
        {
            Console.WriteLine("\n--- Running Parallel Async Tasks ---");
            var medicines = medicineService.GetAllMedicines();
            var stocks = stockService.GetAllStocks();
            var prescriptions = prescriptionService.GetAllPrescriptions();
            var orders = orderService.GetAllOrders();

            var sampleOrder = orders.FirstOrDefault() ?? new Order(0, new Customer(0, "Guest", "User", "guest@medicart.com", "N/A"));

            await concurrency.RunParallelWarehouseStockLookupAsync(sampleOrder, stocks);
            await concurrency.RunBulkExpirySweepAsync(medicines, 60);
            await concurrency.RunPrescriptionVerificationQueueAsync(prescriptions);
            await concurrency.RunDashboardLoadAsync(medicines, stocks, prescriptions, orders);
        }

        private static int ReadInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int val)) return val;
                Console.WriteLine("Please enter a valid integer.");
            }
        }

        private static decimal ReadDecimal(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (decimal.TryParse(Console.ReadLine(), out decimal val)) return val;
                Console.WriteLine("Please enter a valid decimal amount.");
            }
        }

        private static DateOnly ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (DateOnly.TryParse(Console.ReadLine(), out DateOnly val)) return val;
                Console.WriteLine("Please enter a valid date in yyyy-MM-dd format.");
            }
        }

        private static string ReadString(string prompt)
        {
            Console.Write(prompt);
            return Console.ReadLine()?.Trim() ?? string.Empty;
        }
    }
}