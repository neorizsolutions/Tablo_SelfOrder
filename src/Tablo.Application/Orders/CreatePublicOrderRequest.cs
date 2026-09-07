using System.Collections.Generic;

namespace Tablo.Application.Orders
{
    public record CreatePublicOrderRequest(
        string QrToken,
        IEnumerable<CreateOrderItemRequest> Items,
        string? IdempotencyToken = null,
        string? CustomerName = null,
        string? CustomerPhone = null
    );
}
