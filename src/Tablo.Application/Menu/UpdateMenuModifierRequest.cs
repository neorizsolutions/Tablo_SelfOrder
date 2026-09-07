using System;

namespace Tablo.Application.Menu
{
    public record UpdateMenuModifierRequest(
        string Name,
        decimal Price,
        bool IsActive
    );
}
