using System.Collections.Generic;
using Tablo.Domain.Enums;

namespace Tablo.Application.CounterBilling
{
    public class SubmitCounterBillRequest
    {
        public List<CounterBillItemRequest> Items { get; set; } = new();
        public FulfillmentType? FulfillmentType { get; set; }
        public bool DeferPayment { get; set; }
        public decimal AmountTendered { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string IdempotencyKey { get; set; } = string.Empty;
    }
}

