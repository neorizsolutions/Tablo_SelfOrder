using System;

namespace Tablu.Application.Orders
{
    public record CreateOrderItemRequest(
        Guid MenuItemId,
        int Quantity
    );
}
