using System;
using System.Threading;
using System.Threading.Tasks;

namespace Tablo.Application.CounterBilling
{
    public interface ICounterBillingService
    {
        Task<CounterMenuResponse> GetCounterMenuAsync(CancellationToken cancellationToken = default);
        Task<CounterBillResponse> SubmitCounterBillAsync(SubmitCounterBillRequest request, CancellationToken cancellationToken = default);
        Task<CounterBillResponse> CollectPaymentAsync(Guid orderId, CollectCounterPaymentRequest request, CancellationToken cancellationToken = default);
        Task<System.Collections.Generic.List<CounterBillResponse>> GetUnpaidBillsAsync(CancellationToken cancellationToken = default);
        Task<CounterBillResponse> GetBillByIdAsync(Guid orderId, CancellationToken cancellationToken = default);
        Task<CounterBillResponse> GetBillByOrderNumberAsync(string orderNumber, CancellationToken cancellationToken = default);
    }
}

