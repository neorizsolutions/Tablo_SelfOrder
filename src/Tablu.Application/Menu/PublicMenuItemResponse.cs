using System;

namespace Tablu.Application.Menu
{
    public record PublicMenuItemResponse(
        Guid Id,
        string Name,
        string? Description,
        decimal Price,
        string? Image,
        bool IsAvailable,
        int DisplayOrder
    );
}
