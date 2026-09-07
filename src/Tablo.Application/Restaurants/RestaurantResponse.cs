using System;

namespace Tablo.Application.Restaurants
{
    public record RestaurantResponse(
        Guid Id,
        string Name,
        string? Address,
        string? Phone,
        string? Logo
    );
}
