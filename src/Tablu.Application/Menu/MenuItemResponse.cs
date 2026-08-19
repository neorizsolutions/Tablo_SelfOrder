using System;

namespace Tablu.Application.Menu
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
        int DisplayOrder
    );
}
