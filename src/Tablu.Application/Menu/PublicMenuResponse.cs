using System.Collections.Generic;

namespace Tablu.Application.Menu
{
    public record PublicMenuResponse(
        string RestaurantName,
        string? RestaurantLogo,
        string TableNumber,
        string Currency,
        bool IsOrderingEnabled,
        IEnumerable<PublicMenuCategoryResponse> Categories
    );
}
