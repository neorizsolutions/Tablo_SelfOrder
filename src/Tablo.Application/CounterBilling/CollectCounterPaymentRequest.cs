using System.Collections.Generic;
namespace Tablo.Application.CounterBilling
{
    public class CollectCounterPaymentRequest
    {
        public List<CounterPaymentDetail> Payments { get; set; } = new();
        public decimal CashTendered { get; set; }
    }
    public class CounterPaymentDetail
    {
        public string Method { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }
}
