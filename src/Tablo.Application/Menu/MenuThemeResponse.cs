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
        new MenuThemePreset("Orange & burgundy", "#b45309", "#9f1239"),
        new MenuThemePreset("Navy & gold", "#1e3a5f", "#a16207"),
        new MenuThemePreset("Forest & copper", "#166534", "#b45309"),
        new MenuThemePreset("Teal & coral", "#0f766e", "#c2410c"),
        new MenuThemePreset("Indigo & amber", "#4338ca", "#b45309"),
        new MenuThemePreset("Plum & gold", "#701a75", "#a16207"),
        new MenuThemePreset("Espresso & caramel", "#4a2c20", "#a16207"),
        new MenuThemePreset("Olive & terracotta", "#4d5d23", "#b45309"),
        new MenuThemePreset("Ruby & charcoal", "#be123c", "#334155"),
        new MenuThemePreset("Ocean & orange", "#0369a1", "#c2410c"),
        new MenuThemePreset("Emerald & navy", "#047857", "#1e3a5f"),
        new MenuThemePreset("Charcoal & teal", "#292524", "#0f766e"),
        new MenuThemePreset("Purple & copper", "#7e22ce", "#b45309"),
        new MenuThemePreset("Brick & olive", "#991b1b", "#4d5d23"),
        new MenuThemePreset("Sapphire & rose", "#1e40af", "#be185d"),
        new MenuThemePreset("Pine & plum", "#14532d", "#701a75"),
        new MenuThemePreset("Chocolate & burgundy", "#78350f", "#881337"),
        new MenuThemePreset("Midnight & emerald", "#0f172a", "#047857"),
        new MenuThemePreset("Wine & slate", "#881337", "#475569"),
        new MenuThemePreset("Petrol & mustard", "#164e63", "#a16207"),
        new MenuThemePreset("Aubergine & teal", "#581c87", "#0f766e"),
        new MenuThemePreset("Rust & navy", "#9a3412", "#1e3a5f"),
        new MenuThemePreset("Moss & berry", "#3f6212", "#9d174d"),
        new MenuThemePreset("Royal blue & forest", "#1d4ed8", "#166534"),
        new MenuThemePreset("Graphite & copper", "#374151", "#b45309")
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
