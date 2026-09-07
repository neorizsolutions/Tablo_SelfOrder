using System;

namespace Tablo.Application.Menu
{
    public record PublicMenuModifierResponse(
        Guid Id,
        string Name,
        decimal Price
    );
}
