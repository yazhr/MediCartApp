using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MediCartApp.Dao;
using MediCartApp.Entity;
using MediCartApp.Service;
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
            ICustomerService customerService = new CustomerService(new CustomerDao(dbContext));
            IMedicineService medicineService = new MedicineService(dbContext);
            IWarehousService warehousService = new WarehousService(new WarehouseDao(dbContext));
            IStockService stockService = new StockService(new StockDao(dbContext));
            IPrescriptionService prescriptionService = new PrescriptionService(new PrescriptionDao(dbContext));
            IOrderService orderService = new OrderService(new SqlOrderRepository(dbContext));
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
                Console.WriteLine("4. Manage Prescriptions");
                Console.WriteLine("5. Pharmacist: Verify Pending Prescriptions");
                Console.WriteLine("6. Manage Orders");
                Console.WriteLine("7. Checkout Order");
                Console.WriteLine("8. View Reports (Low Stock / Near Expiry / Top Selling / Revenue)");
                Console.WriteLine("9. Run Concurrency Operations Demo");
                Console.WriteLine("0. Exit");
                Console.Write("Select an option (0-9): ");

                string? choice = Console.ReadLine();
                if (choice == null)
                {
                    exit = true;
                    DBConnection.CloseConnection();
                    continue;
                }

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
                            HandlePrescriptionsMenu(customerService, prescriptionService);
                            break;
                        case "5":
                            HandleVerifyPrescription(prescriptionService);
                            break;
                        case "6":
                            HandleOrdersMenu(customerService, medicineService, prescriptionService, orderService);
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
            Console.WriteLine("1. List Warehouses | 2. Get Warehouse | 3. Add Warehouse | 4. Update Warehouse | 5. Delete Warehouse");
            Console.WriteLine("6. List Stock | 7. Get Stock | 8. Add Stock | 9. Update Stock | 10. Delete Stock");
            Console.WriteLine("11. Reserve | 12. Release | 13. Restock");
            Console.Write("Choice: ");

            switch (Console.ReadLine())
            {
                case "1":
                    foreach (var warehouse in warehousService.GetAllWarehouses())
                        Console.WriteLine($"#{warehouse.WarehouseID}: {warehouse.WarehouseName}, {warehouse.City}");
                    break;
                case "2":
                    var foundWarehouse = warehousService.GetWarehousById(ReadInt("Warehouse ID: "));
                    Console.WriteLine(foundWarehouse == null ? "Warehouse not found." : $"#{foundWarehouse.WarehouseID}: {foundWarehouse.WarehouseName}, {foundWarehouse.City}");
                    break;
                case "3":
                    var newWarehouse = new Warehouse(0, ReadString("Warehouse name: "), ReadString("City: "));
                    Console.WriteLine(warehousService.AddWarehous(newWarehouse) ? "Warehouse added." : "Warehouse was not added.");
                    break;
                case "4":
                    var updatedWarehouse = new Warehouse(ReadInt("Warehouse ID: "), ReadString("Warehouse name: "), ReadString("City: "));
                    Console.WriteLine(warehousService.UpdateWarehous(updatedWarehouse) ? "Warehouse updated." : "Warehouse not found.");
                    break;
                case "5":
                    Console.WriteLine(warehousService.DeleteWarehous(ReadInt("Warehouse ID: ")) ? "Warehouse deleted." : "Warehouse not found.");
                    break;
                case "6":
                    foreach (var stock in stockService.GetAllStocks())
                        Console.WriteLine($"Stock #{stock.StockID} | MedicineID: {stock.MedicineID} | WarehouseID: {stock.WarehouseID} | Available: {stock.QuantityAvailable}");
                    break;
                case "7":
                    var foundStock = stockService.GetStockById(ReadInt("Stock ID: "));
                    Console.WriteLine(foundStock == null ? "Stock record not found." : $"#{foundStock.StockID}: medicine {foundStock.MedicineID}, warehouse {foundStock.WarehouseID}, quantity {foundStock.QuantityAvailable}");
                    break;
                case "8":
                    var newStock = new Stock(0, ReadInt("Medicine ID: "), ReadInt("Warehouse ID: "), ReadInt("Quantity: "));
                    Console.WriteLine(stockService.AddStock(newStock) ? $"Stock added as #{newStock.StockID}." : "Stock was not added.");
                    break;
                case "9":
                    var updatedStock = new Stock(ReadInt("Stock ID: "), ReadInt("Medicine ID: "), ReadInt("Warehouse ID: "), ReadInt("Quantity: "));
                    Console.WriteLine(stockService.UpdateStock(updatedStock) ? "Stock updated." : "Stock record not found.");
                    break;
                case "10":
                    Console.WriteLine(stockService.DeleteStock(ReadInt("Stock ID: ")) ? "Stock deleted." : "Stock record not found.");
                    break;
                case "11":
                    int reserveWarehouseId = ReadInt("Warehouse ID: ");
                    int reserveMedicineId = ReadInt("Medicine ID: ");
                    int reserveQuantity = ReadInt("Quantity to reserve: ");
                    var reserveMedicine = medicineService.GetMedicineById(reserveMedicineId) ?? throw new InvalidMedicineDataException("Medicine not found.");
                    warehousService.ReserveStock(reserveWarehouseId, reserveMedicine, reserveQuantity);
                    Console.WriteLine($"Reserved {reserveQuantity} units of {reserveMedicine.Name}.");
                    break;
                case "12":
                    int releaseWarehouseId = ReadInt("Warehouse ID: ");
                    int releaseMedicineId = ReadInt("Medicine ID: ");
                    int releaseQuantity = ReadInt("Quantity to release: ");
                    var releaseMedicine = medicineService.GetMedicineById(releaseMedicineId) ?? throw new InvalidMedicineDataException("Medicine not found.");
                    warehousService.ReleaseStock(releaseWarehouseId, releaseMedicine, releaseQuantity);
                    Console.WriteLine($"Released {releaseQuantity} units of {releaseMedicine.Name}.");
                    break;
                case "13":
                    int restockWarehouseId = ReadInt("Warehouse ID: ");
                    int restockMedicineId = ReadInt("Medicine ID: ");
                    int restockQuantity = ReadInt("Quantity to restock: ");
                    warehousService.Restock(restockWarehouseId, restockMedicineId, restockQuantity);
                    Console.WriteLine($"Restocked {restockQuantity} units in warehouse #{restockWarehouseId}.");
                    break;
                default:
                    Console.WriteLine("Invalid warehouse/stock menu selection.");
                    break;
            }
        }

        private static void HandlePrescriptionsMenu(ICustomerService customerService, IPrescriptionService prescriptionService)
        {
            Console.WriteLine("\n--- Prescription Management ---");
            Console.WriteLine("1. Upload | 2. List | 3. Get by ID | 4. Add | 5. Update document | 6. Delete");
            Console.Write("Choice: ");
            switch (Console.ReadLine())
            {
                case "1":
                    HandleUploadPrescription(customerService);
                    break;
                case "2":
                    foreach (var listedPrescription in prescriptionService.GetAllPrescriptions())
                        Console.WriteLine($"Rx #{listedPrescription.PrescriptionID} | Customer #{listedPrescription.Customer?.CustomerID} | {listedPrescription.Status} | {listedPrescription.DocumentPath}");
                    break;
                case "3":
                    var found = prescriptionService.GetPrescriptionById(ReadInt("Prescription ID: "));
                    Console.WriteLine(found == null ? "Prescription not found." : $"Rx #{found.PrescriptionID} | Customer #{found.Customer?.CustomerID} | {found.Status} | {found.DocumentPath}");
                    break;
                case "4":
                    int customerId = ReadInt("Customer ID: ");
                    var customer = customerService.GetCustomerById(customerId);
                    if (customer == null)
                    {
                        Console.WriteLine("Customer not found.");
                        break;
                    }
                    string path = ReadString("Document path: ");
                    var prescription = new Prescription(0, customer, path);
                    Console.WriteLine(prescriptionService.AddPrescription(prescription) ? $"Prescription #{prescription.PrescriptionID} added as Pending." : "Prescription was not added.");
                    break;
                case "5":
                    int updateId = ReadInt("Prescription ID: ");
                    var toUpdate = prescriptionService.GetPrescriptionById(updateId);
                    if (toUpdate == null)
                    {
                        Console.WriteLine("Prescription not found.");
                        break;
                    }
                    toUpdate.DocumentPath = ReadString("New document path: ");
                    Console.WriteLine(prescriptionService.UpdatePrescription(toUpdate) ? "Prescription updated." : "Prescription update failed.");
                    break;
                case "6":
                    Console.WriteLine(prescriptionService.DeletePrescription(ReadInt("Prescription ID: ")) ? "Prescription deleted." : "Prescription not found.");
                    break;
                default:
                    Console.WriteLine("Invalid prescription menu selection.");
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
                .Where(p => string.Equals(p.Status, "Pending", StringComparison.OrdinalIgnoreCase))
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

        private static void HandleOrdersMenu(
            ICustomerService customerService,
            IMedicineService medicineService,
            IPrescriptionService prescriptionService,
            IOrderService orderService)
        {
            Console.WriteLine("\n--- Order Management ---");
            Console.WriteLine("1. Create order | 2. List orders | 3. Get order | 4. Attach/update prescription | 5. Delete order");
            Console.Write("Choice: ");
            switch (Console.ReadLine())
            {
                case "1":
                    HandleCreateOrderAndAddItems(customerService, medicineService, prescriptionService, orderService);
                    break;
                case "2":
                    foreach (var order in orderService.GetAllOrders())
                        Console.WriteLine($"Order #{order.OrderID} | Customer #{order.Customer?.CustomerID} | {order.Status} | {order.TotalAmount:C}");
                    break;
                case "3":
                    var found = orderService.GetOrderById(ReadInt("Order ID: "));
                    Console.WriteLine(found == null ? "Order not found." : $"Order #{found.OrderID} | {found.Status} | {found.Items.Count} items | {found.TotalAmount:C}");
                    break;
                case "4":
                    int orderId = ReadInt("Order ID: ");
                    var orderToUpdate = orderService.GetOrderById(orderId);
                    if (orderToUpdate == null)
                    {
                        Console.WriteLine("Order not found.");
                        break;
                    }
                    int prescriptionId = ReadInt("Prescription ID (0 to detach): ");
                    if (prescriptionId == 0)
                    {
                        orderToUpdate.Prescription = null;
                    }
                    else
                    {
                        var prescription = prescriptionService.GetPrescriptionById(prescriptionId);
                        if (prescription == null || prescription.Customer?.CustomerID != orderToUpdate.Customer?.CustomerID)
                        {
                            Console.WriteLine("Prescription not found for this order's customer.");
                            break;
                        }
                        orderToUpdate.Prescription = prescription;
                    }
                    Console.WriteLine(orderService.UpdateOrder(orderToUpdate) ? "Order updated." : "Order update failed.");
                    break;
                case "5":
                    Console.WriteLine(orderService.DeleteOrder(ReadInt("Order ID: ")) ? "Order deleted." : "Order not found.");
                    break;
                default:
                    Console.WriteLine("Invalid order menu selection.");
                    break;
            }
        }

        private static void HandleCreateOrderAndAddItems(
            ICustomerService customerService,
            IMedicineService medicineService,
            IPrescriptionService prescriptionService,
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
            int prescriptionId = ReadInt("Approved prescription ID for this order (0 if none): ");
            if (prescriptionId > 0)
            {
                var prescription = prescriptionService.GetPrescriptionById(prescriptionId);
                if (prescription == null || prescription.Customer?.CustomerID != customer.CustomerID)
                {
                    Console.WriteLine("Prescription not found for this customer; order creation cancelled.");
                    return;
                }
                order.Prescription = prescription;
            }

            while (true)
            {
                int medId = ReadInt("Enter Medicine ID to add (0 to finish): ");
                if (medId == 0) break;
                if (medId < 0)
                {
                    Console.WriteLine("Medicine ID must be positive.");
                    continue;
                }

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
            var order = OrderService.RequireOrder(orderService.GetOrderById(orderId), orderId);
            orderService.Checkout(order);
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
                string? input = Console.ReadLine();
                if (input == null) throw new EndOfStreamException("Console input ended.");
                if (int.TryParse(input, out int val)) return val;
                Console.WriteLine("Please enter a valid integer.");
            }
        }

        private static decimal ReadDecimal(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (input == null) throw new EndOfStreamException("Console input ended.");
                if (decimal.TryParse(input, out decimal val)) return val;
                Console.WriteLine("Please enter a valid decimal amount.");
            }
        }

        private static DateOnly ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string? input = Console.ReadLine();
                if (input == null) throw new EndOfStreamException("Console input ended.");
                if (DateOnly.TryParse(input, out DateOnly val)) return val;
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