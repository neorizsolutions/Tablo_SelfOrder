using System;
using System.Collections.Generic;
using Tablo.Domain.Common;
using Tablo.Domain.Enums;
using Tablo.Domain.Exceptions;

namespace Tablo.Domain.Entities
{
    public class Order : BaseEntity
    {
        public string OrderNumber { get; set; } = string.Empty;
        public string PublicOrderToken { get; set; } = string.Empty;
        public OrderStatus Status { get; set; } = OrderStatus.PendingPayment;
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; } = 0.00m;
        public decimal Tax { get; set; }
        public decimal ServiceCharge { get; set; }
        public decimal Total { get; set; }

        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;

        public Guid? RestaurantTableId { get; set; }
        public RestaurantTable? Table { get; set; }

        public Guid? CashierId { get; set; }
        public Employee? Cashier { get; set; }

        public OrderChannel Channel { get; set; } = OrderChannel.SelfService;
        public FulfillmentType FulfillmentType { get; set; } = FulfillmentType.Pickup;
        public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();

        public string? IdempotencyToken { get; set; }
        public string? IdempotencyPayloadHash { get; set; }

        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }

        public bool BillProcessed { get; set; } = false;
        public DateTime? BillProcessedAtUtc { get; set; }

        public void MarkPaid()
        {
            if (Status != OrderStatus.PendingPayment)
            {
                throw new DomainException($"Cannot mark order as Paid from {Status} state. Order must be PendingPayment.");
            }
            Status = OrderStatus.Paid;
            PaymentStatus = PaymentStatus.Paid;
            LastModifiedUtc = DateTime.UtcNow;
        }

        public void MarkPaymentFailed()
        {
            if (Status != OrderStatus.PendingPayment)
            {
                throw new DomainException($"Cannot mark order as PaymentFailed from {Status} state.");
            }
            Status = OrderStatus.PaymentFailed;
            PaymentStatus = PaymentStatus.Failed;
            LastModifiedUtc = DateTime.UtcNow;
        }

        public void Cancel()
        {
            if (Status != OrderStatus.PendingPayment && Status != OrderStatus.PaymentFailed)
            {
                throw new DomainException($"Cannot cancel order that is in {Status} state. Only PendingPayment or PaymentFailed orders can be cancelled.");
            }
            Status = OrderStatus.Cancelled;
            LastModifiedUtc = DateTime.UtcNow;
        }
    }
}
