using System;
using System.Collections.Generic;

namespace Tablo.Application.Orders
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
        Guid? RestaurantTableId,
        string Channel,
        string FulfillmentType,
        string PaymentStatus,
        IEnumerable<OrderItemResponse> Items,
        DateTime CreatedAtUtc,
        string PublicOrderToken,
        string? CustomerName = null,
        string? CustomerPhone = null,
        bool BillProcessed = false,
        DateTime? BillProcessedAtUtc = null,
        string? RestaurantName = null,
        string? RestaurantAddress = null,
        string? RestaurantPhone = null,
        string? RestaurantLogoUrl = null
    );
}
