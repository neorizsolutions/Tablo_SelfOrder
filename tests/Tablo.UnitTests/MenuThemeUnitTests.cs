using FluentAssertions;
using Tablo.Application.Menu;
using Tablo.Domain.Entities;
using Xunit;

namespace Tablo.UnitTests;

public class MenuThemeUnitTests
{
    [Fact]
    public void DisabledCustomization_UsesTabloColorsDespiteSavedCustomColors()
    {
        var restaurant = new Restaurant { MenuPrimaryColor = "#112233", MenuAccentColor = "#445566" };
        MenuThemeResponse.FromRestaurant(restaurant).Should().Be(new MenuThemeResponse("#008a3b", "#006b2e"));
    }

    [Fact]
    public void EnabledCustomization_UsesRestaurantColors()
    {
        var restaurant = new Restaurant
        {
            CustomMenuThemeEnabled = true, MenuPrimaryColor = "#1d4ed8", MenuAccentColor = "#0f766e"
        };
        MenuThemeResponse.FromRestaurant(restaurant).Should().Be(new MenuThemeResponse("#1d4ed8", "#0f766e"));
    }

    [Theory]
    [InlineData("#1D4ED8", "#0F766E", true)]
    [InlineData("#1d4ed8", "#be185d", false)]
    [InlineData("linear-gradient(red,blue)", "#006b2e", false)]
    public void ThemeSelection_RequiresAnApprovedColorPair(string primary, string accent, bool expected)
    {
        MenuThemeResponse.IsPreset(primary, accent).Should().Be(expected);
    }

    [Fact]
    public void SavedFreeColors_FallBackToDefaultTheme()
    {
        var restaurant = new Restaurant
        {
            CustomMenuThemeEnabled = true, MenuPrimaryColor = "#112233", MenuAccentColor = "#445566"
        };
        MenuThemeResponse.FromRestaurant(restaurant).Should().Be(new MenuThemeResponse("#008a3b", "#006b2e"));
    }
}
