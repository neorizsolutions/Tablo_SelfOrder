using System;
using System.Collections.Generic;

namespace Tablu.Application.Orders
{
    public record PublicOrderResponse(
        string OrderNumber,
        string RestaurantName,
        string TableNumber,
        string Status,
        decimal Subtotal,
        decimal Discount,
        decimal Tax,
        decimal ServiceCharge,
        decimal Total,
        IEnumerable<PublicOrderItemResponse> Items,
        DateTime CreatedAtUtc,
        string PublicOrderToken
    );
}
