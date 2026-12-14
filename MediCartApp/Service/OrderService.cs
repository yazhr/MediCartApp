using System;
using System.Collections.Generic;
using System.Linq;
using MediCartApp.Entity;
using MediCartApp.Exceptions;
using MediCartApp.Dao;

namespace MediCartApp.Service
{
    public class OrderService : IOrderService
    {
        private readonly IOrderDao _orderDao;
        private readonly IOrderRepository _orderRepository;

        public OrderService(IOrderDao orderDao, IOrderRepository? orderRepository = null)
        {
            _orderDao = orderDao;
            _orderRepository = orderRepository ?? orderDao;
        }

        public OrderService(DatabaseContext db, IOrderRepository? orderRepository = null)
            : this(new SqlOrderRepository(db), orderRepository)
        {
        }

        public static Order RequireOrder(Order? order, int orderId)
        {
            return order ?? throw new OrderNotFoundException($"Order with ID {orderId} was not found.");
        }

        public Order? GetOrderById(int orderId) => _orderDao.GetById(orderId);

        public List<Order> GetAllOrders() => _orderDao.GetAll();

        public bool AddOrder(Order orderData)
        {
            ArgumentNullException.ThrowIfNull(orderData);
            if (orderData.Customer == null || orderData.Customer.CustomerID <= 0 || orderData.Items.Count == 0)
                throw new ArgumentException("An order requires a customer and at least one item.", nameof(orderData));
            if (orderData.Items.Any(m => m.MedicineID <= 0))
                throw new ArgumentException("Every order item must have a valid medicine ID.", nameof(orderData));
            var expiredMedicine = orderData.Items.FirstOrDefault(m => m.IsExpired());
            if (expiredMedicine != null)
                throw new ExpiredMedicineException($"Medicine '{expiredMedicine.Name}' is expired.");
            if (orderData.Prescription != null && orderData.Prescription.Customer?.CustomerID != orderData.Customer.CustomerID)
                throw new ArgumentException("The attached prescription must belong to the order customer.", nameof(orderData));

            return _orderRepository.SaveOrder(orderData);
        }

        public bool UpdateOrder(Order orderData)
        {
            ArgumentNullException.ThrowIfNull(orderData);
            if (orderData.OrderID <= 0)
                throw new ArgumentOutOfRangeException(nameof(orderData), "Order ID must be positive.");
            if (string.IsNullOrWhiteSpace(orderData.Status) || orderData.TotalAmount < 0)
                throw new ArgumentException("Order status is required and total amount cannot be negative.", nameof(orderData));
            if (orderData.Prescription != null && orderData.Prescription.Customer?.CustomerID != orderData.Customer?.CustomerID)
                throw new ArgumentException("The attached prescription must belong to the order customer.", nameof(orderData));

            return _orderDao.Update(orderData);
        }

        public bool DeleteOrder(int orderId)
        {
            if (orderId <= 0)
                throw new ArgumentOutOfRangeException(nameof(orderId), "Order ID must be positive.");

            return _orderDao.Delete(orderId);
        }

        public void AddItem(Order order, Medicine medicine)
        {
            if (medicine.IsExpired())
                throw new ExpiredMedicineException($"Medicine '{medicine.Name}' expired on {medicine.ExpiryDate}.");

            order.Items.Add(medicine);
            order.TotalAmount += medicine.Price;
        }

        public void Checkout(Order order)
        {
            ArgumentNullException.ThrowIfNull(order);
            if (order.OrderID <= 0)
                throw new ArgumentOutOfRangeException(nameof(order), "A saved order is required for checkout.");
            if (string.Equals(order.Status, "Shipped", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Order #{order.OrderID} has already been shipped.");
            if (string.Equals(order.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Order #{order.OrderID} has been rejected and cannot be checked out.");

            try
            {
                order.Checkout();
            }
            catch (PrescriptionRequiredException)
            {
                order.HoldForVerification();
                if (!UpdateOrder(order))
                    throw new OrderNotFoundException($"Order #{order.OrderID} was not found while placing it on hold.");
                throw;
            }

            OrderCheckoutResult result = _orderDao.Checkout(order);
            if (result.InsufficientMedicineId.HasValue)
            {
                order.Status = "Rejected";
                UpdateOrder(order);
                throw new InsufficientStockException(
                    $"Medicine #{result.InsufficientMedicineId.Value} requires {result.RequestedQuantity} units, but only {result.AvailableQuantity} are available in warehouse #{result.WarehouseId}.");
            }
            if (!result.OrderUpdated)
                throw new OrderNotFoundException($"Order #{order.OrderID} was not found.");
        }
    }
}
