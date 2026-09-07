using System;
using System.Collections.Generic;

namespace Tablo.Application.Orders
{
    public record CreateOrderRequest(
        Guid? TableId,
        IEnumerable<CreateOrderItemRequest> Items
    );
}
