using System.Collections.Generic;

namespace Tablo.Application.Menu
{
    public record PublicMenuResponse(
        string RestaurantName,
        string? RestaurantLogo,
        string? TableNumber,
        string Currency,
        bool IsOrderingEnabled,
        IEnumerable<PublicMenuCategoryResponse> Categories,
        MenuThemeResponse? Theme = null
    );
}
