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
            CustomMenuThemeEnabled = true, MenuPrimaryColor = "#112233", MenuAccentColor = "#445566"
        };
        MenuThemeResponse.FromRestaurant(restaurant).Should().Be(new MenuThemeResponse("#112233", "#445566"));
    }
}
