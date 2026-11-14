using System;
using System.Collections.Generic;

namespace Tablo.Application.Menu
{
    public record MenuItemResponse(
        Guid Id,
        Guid RestaurantId,
        Guid MenuCategoryId,
        string Name,
        string? Description,
        decimal Price,
        string? Image,
        bool IsAvailable,
        bool IsActive,
        int DisplayOrder,
        bool StockTrackingEnabled,
        int? StockQuantity,
        int? LowStockThreshold,
        IEnumerable<MenuModifierResponse> Modifiers,
        int ReservedQuantity = 0,
        int? AvailableQuantity = null
    );
}
