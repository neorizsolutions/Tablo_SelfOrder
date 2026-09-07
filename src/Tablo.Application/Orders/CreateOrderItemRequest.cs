using System;

namespace Tablo.Application.Orders
{
    public record CreateOrderItemRequest(
        Guid MenuItemId,
        int Quantity,
        System.Collections.Generic.IEnumerable<Guid>? ModifierIds = null
    );
}
