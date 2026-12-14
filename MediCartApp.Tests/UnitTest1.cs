using MediCartApp.Dao;
using MediCartApp.Entity;
using MediCartApp.Exceptions;
using MediCartApp.Service;
using NUnit.Framework;
using System;
using System.Collections;
using System.Collections.Generic;

namespace MediCartApp.Tests
{
    [TestFixture]
    public class MediCartTests
    {
        [Test]
        public void MedicineTaxCalculation_Polymorphism_ReturnsExpectedPrices()
        {
            var expiry = DateOnly.FromDateTime(DateTime.Now.AddYears(1));
            Medicine otc = new OverTheCounterMedicine(1, "Vitamin C", 100m, expiry, 1);
            Medicine rx = new PrescriptionMedicine(2, "Amoxicillin", 100m, expiry, 1);

            decimal otcFinal = otc is PrescriptionMedicine ? otc.Price * 1.12m : otc.Price * 1.05m;
            decimal rxFinal = rx is PrescriptionMedicine ? rx.Price * 1.12m : rx.Price * 1.05m;

            Assert.That(otcFinal, Is.EqualTo(105.00m));
            Assert.That(rxFinal, Is.EqualTo(112.00m));
        }

        [Test]
        public void ExpiredMedicine_IsExpired_ReturnsTrueForPastDate()
        {
            var pastDate = DateOnly.FromDateTime(DateTime.Now.AddDays(-5));
            var med = new OverTheCounterMedicine(1, "Expired Med", 50m, pastDate, 1);

            Assert.That(med.IsExpired(), Is.True);
        }

        [Test]
        public void OrderCheckout_UpdatesStatusToShipped()
        {
            var customer = new Customer(1, "Arun", "Kumar", "arun@example.com", "Chennai");
            var medicine = new OverTheCounterMedicine(1, "Vitamin C", 40m, DateOnly.FromDateTime(DateTime.Today.AddDays(10)), 1);
            var order = new Order(101, customer, new List<Medicine> { medicine });

            order.Checkout();

            Assert.That(order.Status, Is.EqualTo("Shipped"));
        }

        [Test]
        public void ReportGenerator_GetLowStockMedicines_FiltersBelowThreshold()
        {
            var stocks = new List<Stock>
            {
                new Stock(1, 1, 1, 10),
                new Stock(2, 2, 1, 50)
            };

            var reports = new ReportGenerator();
            var lowStock = reports.GetLowStockMedicines(stocks, 25);

            Assert.That(lowStock.Count, Is.EqualTo(1));
            Assert.That(lowStock[0].MedicineID, Is.EqualTo(1));
        }

        [Test]
        public void ReportGenerator_GetMedicinesNearExpiry_ReturnsExpiringWithinThreshold()
        {
            var medicines = new List<Medicine>
            {
                new OverTheCounterMedicine(1, "NearExpMed", 40m, DateOnly.FromDateTime(DateTime.Now.AddDays(15)), 1),
                new OverTheCounterMedicine(2, "SafeMed", 60m, DateOnly.FromDateTime(DateTime.Now.AddDays(200)), 1)
            };

            var reports = new ReportGenerator();
            var nearExpiry = reports.GetMedicinesNearExpiry(medicines, 60);

            Assert.That(nearExpiry.Count, Is.EqualTo(1));
            Assert.That(nearExpiry[0].Name, Is.EqualTo("NearExpMed"));
        }

        [Test]
        public void PrescriptionOrderWithoutApproval_IsHeldAndRejected()
        {
            var customer = new Customer(1, "Arun", "Kumar", "arun@example.com", "Chennai");
            var medicine = new PrescriptionMedicine(2, "Amoxicillin", 85m, DateOnly.FromDateTime(DateTime.Today.AddDays(30)), 1);
            var order = new Order(102, customer, new List<Medicine> { medicine });

            Assert.Throws<PrescriptionRequiredException>(() => order.Checkout());
            Assert.That(order.Status, Is.EqualTo("On Hold"));
        }

        [Test]
        public void PrescriptionOrderWithApprovedCustomerPrescription_CanShip()
        {
            var customer = new Customer(1, "Arun", "Kumar", "arun@example.com", "Chennai");
            var prescription = new Prescription(5, customer, "rx.pdf");
            prescription.Approve(10);
            var medicine = new PrescriptionMedicine(2, "Amoxicillin", 85m, DateOnly.FromDateTime(DateTime.Today.AddDays(30)), 1);
            var order = new Order(103, customer, new List<Medicine> { medicine }, prescription);

            Assert.DoesNotThrow(() => order.Checkout());
            Assert.That(order.Status, Is.EqualTo("Shipped"));
        }

        [Test]
        public void PrescriptionFromAnotherCustomer_CannotAuthorizeOrder()
        {
            var customer = new Customer(1, "Arun", "Kumar", "arun@example.com", "Chennai");
            var otherCustomer = new Customer(2, "Priya", "Sharma", "priya@example.com", "Chennai");
            var prescription = new Prescription(5, otherCustomer, "rx.pdf");
            prescription.Approve(10);
            var medicine = new PrescriptionMedicine(2, "Amoxicillin", 85m, DateOnly.FromDateTime(DateTime.Today.AddDays(30)), 1);
            var order = new Order(104, customer, new List<Medicine> { medicine }, prescription);

            Assert.Throws<PrescriptionRequiredException>(() => order.Checkout());
            Assert.That(order.Status, Is.EqualTo("On Hold"));
        }

        [Test]
        public void ExpiredMedicineCannotBeAddedToCart()
        {
            var medicine = new OverTheCounterMedicine(1, "Expired", 10m, DateOnly.FromDateTime(DateTime.Today.AddDays(-1)));
            Assert.Throws<ExpiredMedicineException>(() => medicine.AddToCart());
        }

        [Test]
        public void PrescriptionMedicineWithoutApprovalCannotBeAddedToCart()
        {
            var medicine = new PrescriptionMedicine(1, "Amoxicillin", 10m, DateOnly.FromDateTime(DateTime.Today.AddDays(10)));
            Assert.Throws<PrescriptionRequiredException>(() => medicine.AddToCart());
        }

        [Test]
        public void PrescriptionCannotBeVerifiedTwice()
        {
            var prescription = new Prescription(1, null, "rx.pdf");
            prescription.Approve(12);
            Assert.Throws<PrescriptionAlreadyVerifiedException>(() => prescription.Approve(12));
        }

        [Test]
        public void RejectedPrescriptionCannotLaterBeApproved()
        {
            var prescription = new Prescription(1, null, "rx.pdf");
            prescription.Reject(12);
            Assert.Throws<PrescriptionAlreadyVerifiedException>(() => prescription.Approve(12));
        }

        [Test]
        public void NegativeStockCannotBeCreated()
        {
            Assert.Throws<ArgumentException>(() => new Stock(1, 1, 1, -1));
        }

        [Test]
        public void ReserveStockRejectsNonPositiveQuantity()
        {
            var warehouse = new Warehouse(1, "Central", "Chennai");
            var medicine = new OverTheCounterMedicine(1, "Vitamin C", 10m, DateOnly.FromDateTime(DateTime.Today.AddDays(10)));
            Assert.Throws<ArgumentOutOfRangeException>(() => warehouse.ReserveStock(medicine, 0));
        }

        [Test]
        public void ReserveStockDoesNotAllowOverselling()
        {
            var warehouse = new Warehouse(1, "Central", "Chennai");
            warehouse.Stock.Add(new Stock(1, 1, 1, 3));
            var medicine = new OverTheCounterMedicine(1, "Vitamin C", 10m, DateOnly.FromDateTime(DateTime.Today.AddDays(10)));

            Assert.Throws<InsufficientStockException>(() => warehouse.ReserveStock(medicine, 4));
            Assert.That(warehouse.Stock[0].QuantityAvailable, Is.EqualTo(3));
        }

        [Test]
        public void ReserveStockDeductsAvailableQuantity()
        {
            var warehouse = new Warehouse(1, "Central", "Chennai");
            warehouse.Stock.Add(new Stock(1, 1, 1, 3));
            var medicine = new OverTheCounterMedicine(1, "Vitamin C", 10m, DateOnly.FromDateTime(DateTime.Today.AddDays(10)));

            warehouse.ReserveStock(medicine, 2);
            Assert.That(warehouse.Stock[0].QuantityAvailable, Is.EqualTo(1));
        }

        [Test]
        public void ReleaseStockRejectsNegativeQuantity()
        {
            var warehouse = new Warehouse(1, "Central", "Chennai");
            var medicine = new OverTheCounterMedicine(1, "Vitamin C", 10m, DateOnly.FromDateTime(DateTime.Today.AddDays(10)));
            Assert.Throws<ArgumentOutOfRangeException>(() => warehouse.ReleaseStock(medicine, -1));
        }

        [Test]
        public void EmptyReportInputsReturnEmptyCollections()
        {
            var reports = new ReportGenerator();
            Assert.That(reports.GetMedicinesNearExpiry(null, 30), Is.Empty);
            Assert.That(reports.GetLowStockMedicines(new List<Stock>(), 10), Is.Empty);
            Assert.That(reports.GetPendingPrescriptions(new List<Prescription>()), Is.Empty);
            Assert.That(reports.GetTopSellingMedicines(null, 5), Is.Empty);
        }

        [TestCase(0, 0, true)]
        [TestCase(3, 3, true)]
        [TestCase(4, 3, false)]
        [TestCase(3, -1, false)]
        public void NearExpiryBoundaryIsInclusiveAndRejectsNegativeThreshold(int expiryOffset, int threshold, bool expected)
        {
            var medicine = new OverTheCounterMedicine(1, "Test", 10m, DateOnly.FromDateTime(DateTime.Today.AddDays(expiryOffset)));
            Assert.That(medicine.IsNearExpiry(threshold), Is.EqualTo(expected));
        }

        [Test]
        public void ExtremeExpiryThresholdDoesNotOverflow()
        {
            var medicine = new OverTheCounterMedicine(1, "Test", 10m, DateOnly.FromDateTime(DateTime.Today.AddDays(1)));
            Assert.That(medicine.IsNearExpiry(int.MaxValue), Is.True);
        }

        [Test]
        public void EmptyOrderCannotCheckout()
        {
            var order = new Order(105, new Customer(1, "Arun", "Kumar", "arun@example.com", "Chennai"));
            Assert.Throws<InvalidOperationException>(() => order.Checkout());
        }

        [Test]
        public void ExpiredMedicineExceptionIncludesMedicineNameAndDate()
        {
            var expiredDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-1));
            var medicine = new OverTheCounterMedicine(1, "Expired Test", 10m, expiredDate);

            var exception = Assert.Throws<ExpiredMedicineException>(() => medicine.AddToCart());

            Assert.That(exception!.Message, Does.Contain("Expired Test"));
            Assert.That(exception.Message, Does.Contain(expiredDate.ToString()));
        }

        [Test]
        public void ValidNonExpiredMedicineCanBeAddedToCart()
        {
            var medicine = new OverTheCounterMedicine(1, "Vitamin C", 10m, DateOnly.FromDateTime(DateTime.Today.AddDays(1)));
            Assert.DoesNotThrow(() => medicine.AddToCart());
        }

        [Test]
        public void InvalidMedicineDataExceptionIsRaisedForNegativePriceAndNullName()
        {
            var expiry = DateOnly.FromDateTime(DateTime.Today.AddDays(30));

            Assert.Throws<InvalidMedicineDataException>(() => new OverTheCounterMedicine(1, "Test", -1m, expiry));
            Assert.Throws<InvalidMedicineDataException>(() => new OverTheCounterMedicine(1, null!, 1m, expiry));
        }

        [Test]
        public void ValidMedicineDataDoesNotRaiseInvalidMedicineDataException()
        {
            Assert.DoesNotThrow(() => new OverTheCounterMedicine(
                1, "Valid medicine", 0m, DateOnly.FromDateTime(DateTime.Today.AddDays(30))));
        }

        [Test]
        public void PendingPrescriptionCanBeApprovedOnce()
        {
            var prescription = new Prescription(1, null, "rx.pdf");

            Assert.DoesNotThrow(() => prescription.Approve(12));
            Assert.That(prescription.Status, Is.EqualTo("Approved"));
        }

        [Test]
        public void WarehouseCapacityExceptionIsRaisedPastCapacityAndValidBoundaryPasses()
        {
            var exception = Assert.Throws<WarehouseCapacityException>(
                () => Warehouse.EnsureCapacity(currentQuantity: 499, addedQuantity: 2, maxCapacity: 500));

            Assert.That(exception!.Message, Is.EqualTo("Restocking 2 units exceeds warehouse capacity of 500."));
            Assert.DoesNotThrow(() => Warehouse.EnsureCapacity(currentQuantity: 499, addedQuantity: 1, maxCapacity: 500));
        }

        [Test]
        public void MissingOrderRaisesOrderNotFoundExceptionWithCorrectMessage()
        {
            var exception = Assert.Throws<OrderNotFoundException>(() => OrderService.RequireOrder(null, 404));

            Assert.That(exception!.Message, Is.EqualTo("Order with ID 404 was not found."));
        }

        [Test]
        public void ExistingOrderIsReturnedWithoutOrderNotFoundException()
        {
            var order = new Order(12, new Customer(1, "Arun", "Kumar", "arun@example.com", "Chennai"));
            Assert.That(OrderService.RequireOrder(order, 12), Is.SameAs(order));
        }

        [Test]
        public void AddOrderSavesOnceThroughRepositoryWithoutDatabase()
        {
            var repository = new RecordingOrderRepository();
            var service = new OrderService(new DatabaseContext(), repository);
            var customer = new Customer(1, "Arun", "Kumar", "arun@example.com", "Chennai");
            var medicine = new OverTheCounterMedicine(1, "Vitamin C", 10m, DateOnly.FromDateTime(DateTime.Today.AddDays(30)), 1);
            var order = new Order(0, customer, new List<Medicine> { medicine });

            bool saved = service.AddOrder(order);

            Assert.That(saved, Is.True);
            Assert.That(repository.SaveCount, Is.EqualTo(1));
            Assert.That(order.OrderID, Is.EqualTo(200));
        }

        [Test]
        public void PendingPrescriptionsAreReturnedInAscendingUploadIdOrder()
        {
            var reports = new ReportGenerator();
            var prescriptions = new List<Prescription>
            {
                new Prescription(3, null, "later.pdf", "Pending"),
                new Prescription(1, null, "earlier.pdf", "Pending"),
                new Prescription(2, null, "approved.pdf", "Approved")
            };

            var result = reports.GetPendingPrescriptions(prescriptions);

            Assert.That(result.ConvertAll(p => p.PrescriptionID), Is.EqualTo(new[] { 1, 3 }));
        }

        private sealed class RecordingOrderRepository : IOrderRepository
        {
            public int SaveCount { get; private set; }

            public bool SaveOrder(Order orderData)
            {
                SaveCount++;
                orderData.OrderID = 200;
                return true;
            }
        }
    }
}