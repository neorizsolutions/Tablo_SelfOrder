using System;
using System.Collections.Generic;

namespace Tablo.Application.Orders
{
    public record PublicOrderResponse(
        string OrderNumber,
        string RestaurantName,
        string? TableNumber,
        string Status,
        decimal Subtotal,
        decimal Discount,
        decimal Tax,
        decimal ServiceCharge,
        decimal Total,
        IEnumerable<PublicOrderItemResponse> Items,
        DateTime CreatedAtUtc,
        string PublicOrderToken,
        string? CustomerName = null,
        string? CustomerPhone = null,
        // OrderId is included so the frontend can call the payment intent endpoint.
        // This is a Guid — it is NOT a security concern since the endpoint requires the
        // customer to hold the matching publicOrderToken to access order details.
        Guid? OrderId = null,
        DateTime? ReservationExpiresAtUtc = null
    );
}
