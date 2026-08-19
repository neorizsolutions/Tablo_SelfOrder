using System;
using System.Collections.Generic;

namespace Tablu.Application.Orders
{
    public record CreateOrderRequest(
        Guid TableId,
        IEnumerable<CreateOrderItemRequest> Items
    );
}
