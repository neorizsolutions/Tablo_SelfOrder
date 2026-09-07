using System;

namespace Tablo.Application.Menu
{
    public record CreateMenuModifierRequest(
        string Name,
        decimal Price,
        bool IsActive = true
    );
}
