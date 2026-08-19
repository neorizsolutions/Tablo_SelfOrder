using System;
using System.Collections.Generic;

namespace Tablu.Application.Orders
{
    public record OrderResponse(
        Guid Id,
        string OrderNumber,
        string Status,
        decimal Subtotal,
        decimal Discount,
        decimal Tax,
        decimal ServiceCharge,
        decimal Total,
        Guid RestaurantId,
        Guid RestaurantTableId,
        IEnumerable<OrderItemResponse> Items,
        DateTime CreatedAtUtc,
        string PublicOrderToken
    );
}
