using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Tablo.Application.Common.Models;
using Tablo.Application.Orders;

namespace Tablo.Application.Common.Interfaces
{
    public interface IOrderService
    {
        Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
        Task<PagedResponse<OrderResponse>> GetOrdersAsync(PagedRequest request, CancellationToken cancellationToken = default, System.DateOnly? date = null, System.DateTimeOffset? startUtc = null, System.DateTimeOffset? endUtc = null);
        Task<OrderResponse> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<OrderResponse> CancelOrderAsync(Guid id, CancellationToken cancellationToken = default);
        Task<OrderResponse> GetOrderByPublicTokenForScannerAsync(string publicOrderToken, CancellationToken cancellationToken = default);
        Task<OrderResponse> ProcessBillByPublicTokenAsync(string publicOrderToken, CancellationToken cancellationToken = default);

        // Public Operations
        Task<PublicOrderResponse> CreatePublicOrderAsync(CreatePublicOrderRequest request, CancellationToken cancellationToken = default);
        Task<PublicOrderResponse> GetPublicOrderAsync(string publicOrderToken, CancellationToken cancellationToken = default);
        Task<Guid> GetOrderIdByPublicTokenAsync(string publicOrderToken, CancellationToken cancellationToken = default);
        Task ReleasePublicReservationAsync(string publicOrderToken, CancellationToken cancellationToken = default);
    }
}
