using System;
using System.Collections.Generic;

namespace Tablo.Application.CounterBilling
{
    public class CounterBillResponse
    {
        public string PaymentStatus { get; set; } = "Pending";
        public DateTime CreatedAtUtc { get; set; }
        public List<CounterPaymentDetail> Payments { get; set; } = new();
        public string? FulfillmentType { get; set; }
        public Guid OrderId { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string PublicOrderToken { get; set; } = string.Empty;

        public Guid RestaurantId { get; set; }
        public string RestaurantName { get; set; } = string.Empty;
        public string? RestaurantAddress { get; set; }
        public string? RestaurantPhone { get; set; }
        public string? RestaurantLogoUrl { get; set; }

        public string Currency { get; set; } = "INR";
        public decimal Subtotal { get; set; }
        public decimal Tax { get; set; }
        public decimal ServiceCharge { get; set; }
        public decimal Total { get; set; }

        public decimal AmountTendered { get; set; }
        public decimal ChangeGiven { get; set; }
        public string PaymentMethod { get; set; } = "Cash";

        public string? CashierName { get; set; }
        public DateTime PaidAtUtc { get; set; }

        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }

        public List<CounterBillItemDetailResponse> Items { get; set; } = new();
    }

    public class CounterBillItemDetailResponse
    {
        public Guid MenuItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal { get; set; }
        public List<CounterBillModifierDetailResponse> Modifiers { get; set; } = new();
    }

    public class CounterBillModifierDetailResponse
    {
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}

