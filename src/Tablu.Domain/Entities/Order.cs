using System;
using System.Collections.Generic;
using Tablu.Domain.Common;
using Tablu.Domain.Enums;
using Tablu.Domain.Exceptions;

namespace Tablu.Domain.Entities
{
    public class Order : BaseEntity
    {
        public string OrderNumber { get; set; } = string.Empty;
        public string PublicOrderToken { get; set; } = string.Empty;
        public OrderStatus Status { get; set; } = OrderStatus.Placed;
        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; } = 0.00m;
        public decimal Tax { get; set; }
        public decimal ServiceCharge { get; set; }
        public decimal Total { get; set; }

        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;

        public Guid RestaurantTableId { get; set; }
        public RestaurantTable Table { get; set; } = null!;

        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

        public void Accept()
        {
            if (Status != OrderStatus.Placed)
            {
                throw new DomainException($"Cannot transition order from {Status} to Accepted. Order must be Placed.");
            }
            Status = OrderStatus.Accepted;
            LastModifiedUtc = DateTime.UtcNow;
        }

        public void StartPreparing()
        {
            if (Status != OrderStatus.Accepted)
            {
                throw new DomainException($"Cannot transition order from {Status} to Preparing. Order must be Accepted.");
            }
            Status = OrderStatus.Preparing;
            LastModifiedUtc = DateTime.UtcNow;
        }

        public void MarkReady()
        {
            if (Status != OrderStatus.Preparing)
            {
                throw new DomainException($"Cannot transition order from {Status} to Ready. Order must be Preparing.");
            }
            Status = OrderStatus.Ready;
            LastModifiedUtc = DateTime.UtcNow;
        }

        public void Serve()
        {
            if (Status != OrderStatus.Ready)
            {
                throw new DomainException($"Cannot transition order from {Status} to Served. Order must be Ready.");
            }
            Status = OrderStatus.Served;
            LastModifiedUtc = DateTime.UtcNow;
        }

        public void Cancel()
        {
            if (Status != OrderStatus.Placed && Status != OrderStatus.Accepted)
            {
                throw new DomainException($"Cannot cancel order that is in {Status} state. Only Placed or Accepted orders can be cancelled.");
            }
            Status = OrderStatus.Cancelled;
            LastModifiedUtc = DateTime.UtcNow;
        }
    }
}
