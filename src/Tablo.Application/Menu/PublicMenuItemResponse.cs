using System;

namespace Tablo.Application.Menu
{
    public record PublicMenuItemResponse(
        Guid Id,
        string Name,
        string? Description,
        decimal Price,
        string? Image,
        bool IsAvailable,
        int DisplayOrder,
        IEnumerable<PublicMenuModifierResponse> Modifiers
    );
}
