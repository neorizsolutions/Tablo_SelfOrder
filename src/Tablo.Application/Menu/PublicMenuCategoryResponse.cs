using System;
using System.Collections.Generic;

namespace Tablo.Application.Menu
{
    public record PublicMenuCategoryResponse(
        Guid Id,
        string Name,
        string? Description,
        int DisplayOrder,
        IEnumerable<PublicMenuItemResponse> Items
    );
}
