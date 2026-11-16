using Tablo.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Tablo.Application.Menu;

public record MenuThemeResponse(string PrimaryColor, string AccentColor)
{
    public static IReadOnlyList<MenuThemePreset> Presets { get; } = Array.AsReadOnly(new[]
    {
        new MenuThemePreset("Tablo green & white", "#008a3b", "#006b2e"),
        new MenuThemePreset("Blue & teal", "#1d4ed8", "#0f766e"),
        new MenuThemePreset("Burgundy & gold", "#9f1239", "#b45309"),
        new MenuThemePreset("Slate & gold", "#334155", "#a16207"),
        new MenuThemePreset("Violet & rose", "#6d28d9", "#be185d"),
        new MenuThemePreset("Orange & burgundy", "#b45309", "#9f1239")
    });

    public static bool IsPreset(string? primary, string? accent) => Presets.Any(p =>
        string.Equals(p.PrimaryColor, primary, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(p.AccentColor, accent, StringComparison.OrdinalIgnoreCase));

    public static MenuThemeResponse FromRestaurant(Restaurant restaurant) =>
        restaurant.CustomMenuThemeEnabled && IsPreset(restaurant.MenuPrimaryColor, restaurant.MenuAccentColor)
            ? new(restaurant.MenuPrimaryColor, restaurant.MenuAccentColor)
            : new("#008a3b", "#006b2e");
}

public record MenuThemePreset(string Name, string PrimaryColor, string AccentColor);
