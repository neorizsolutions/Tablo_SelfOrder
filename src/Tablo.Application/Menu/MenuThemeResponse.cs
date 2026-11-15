using Tablo.Domain.Entities;

namespace Tablo.Application.Menu;

public record MenuThemeResponse(string PrimaryColor, string AccentColor)
{
    public static MenuThemeResponse FromRestaurant(Restaurant restaurant) =>
        restaurant.CustomMenuThemeEnabled
            ? new(restaurant.MenuPrimaryColor, restaurant.MenuAccentColor)
            : new("#008a3b", "#006b2e");
}
