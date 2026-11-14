using System.Collections.Generic;
using Tablo.Domain.Enums;

namespace Tablo.Application.Orders
{
    public record CreatePublicOrderRequest(
        string QrToken,
        IEnumerable<CreateOrderItemRequest> Items,
        string? IdempotencyToken = null,
        string? CustomerName = null,
        string? CustomerPhone = null,
        FulfillmentType? FulfillmentType = null
    );
}
