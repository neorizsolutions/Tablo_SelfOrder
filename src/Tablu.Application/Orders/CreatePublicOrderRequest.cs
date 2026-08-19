using System.Collections.Generic;

namespace Tablu.Application.Orders
{
    public record CreatePublicOrderRequest(
        string QrToken,
        IEnumerable<CreateOrderItemRequest> Items
    );
}
