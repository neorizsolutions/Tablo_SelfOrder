using System;

namespace Tablo.Application.Menu
{
    public record UpdateMenuItemRequest(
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
