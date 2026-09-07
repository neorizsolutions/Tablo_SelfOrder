using System;

namespace Tablo.Application.Orders
{
    public record OrderItemResponse(
        Guid Id,
        Guid MenuItemId,
        string ItemName,
        decimal UnitPrice,
        int Quantity,
        decimal LineTotal,
        string? SelectedModifiersJson = null
    );
}
