using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Tablu.Application.Orders;

namespace Tablu.Application.Common.Interfaces
{
    public interface IOrderService
    {
        Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
        Task<IEnumerable<OrderResponse>> GetOrdersAsync(CancellationToken cancellationToken = default);
        Task<OrderResponse> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<OrderResponse> AcceptOrderAsync(Guid id, CancellationToken cancellationToken = default);
        Task<OrderResponse> PrepareOrderAsync(Guid id, CancellationToken cancellationToken = default);
        Task<OrderResponse> ReadyOrderAsync(Guid id, CancellationToken cancellationToken = default);
        Task<OrderResponse> ServeOrderAsync(Guid id, CancellationToken cancellationToken = default);
        Task<OrderResponse> CancelOrderAsync(Guid id, CancellationToken cancellationToken = default);

        // Public Operations
        Task<PublicOrderResponse> CreatePublicOrderAsync(CreatePublicOrderRequest request, CancellationToken cancellationToken = default);
        Task<PublicOrderResponse> GetPublicOrderAsync(string publicOrderToken, CancellationToken cancellationToken = default);
    }
}
