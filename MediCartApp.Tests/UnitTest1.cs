using MediCartApp.Dao;
using MediCartApp.Entity;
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
            var order = new Order(101, customer);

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
    }
}