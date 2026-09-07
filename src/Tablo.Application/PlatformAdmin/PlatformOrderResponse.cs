using System;
using System.Collections.Generic;

namespace Tablo.Application.PlatformAdmin
{
    public record PlatformOrderResponse(
        Guid Id,
        string OrderNumber,
        string Status,
        decimal Subtotal,
        decimal Discount,
        decimal Tax,
        decimal ServiceCharge,
        decimal Total,
        Guid RestaurantId,
        string RestaurantName,
        Guid? RestaurantTableId,
        string Channel,
        string FulfillmentType,
        string PaymentStatus,
        IEnumerable<PlatformOrderItemResponse> Items,
        DateTime CreatedAtUtc,
        string PublicOrderToken,
        string? CustomerName = null,
        string? CustomerPhone = null,
        bool BillProcessed = false,
        DateTime? BillProcessedAtUtc = null
    );

    public record PlatformOrderItemResponse(
        Guid Id,
        Guid MenuItemId,
        string ItemName,
        decimal UnitPrice,
        int Quantity,
        decimal LineTotal
    );
}
