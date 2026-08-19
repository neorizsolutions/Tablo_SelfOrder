using System;

namespace Tablu.Application.Restaurants
{
    public record RestaurantResponse(
        Guid Id,
        string Name,
        string? Address,
        string? Phone,
        string? Logo
    );
}
