namespace Tablo.Application.Restaurants
{
    public record UpdateRestaurantRequest(
        string Name,
        string? Address,
        string? Phone,
        string? Logo
    );
}
