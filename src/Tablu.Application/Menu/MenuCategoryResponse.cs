using System;

namespace Tablu.Application.Menu
{
    public record MenuCategoryResponse(
        Guid Id,
        Guid RestaurantId,
        string Name,
        string? Description,
        int DisplayOrder,
        bool IsActive
    );
}
