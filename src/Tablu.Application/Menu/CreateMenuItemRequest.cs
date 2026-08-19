using System;

namespace Tablu.Application.Menu
{
    public record CreateMenuItemRequest(
        Guid MenuCategoryId,
        string Name,
        string? Description,
        decimal Price,
        string? Image,
        bool IsAvailable = true,
        bool IsActive = true,
        int DisplayOrder = 0
    );
}
