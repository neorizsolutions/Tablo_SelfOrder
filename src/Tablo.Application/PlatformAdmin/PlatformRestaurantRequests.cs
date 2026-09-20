namespace Tablo.Application.PlatformAdmin
{
    public record CreatePlatformRestaurantRequest(
        string RestaurantName,
        string OwnerUsername,
        string OwnerEmail,
        string OwnerPassword
    );

    public record UpdatePlatformRestaurantRequest(
        string Name,
        string? Address,
        string? Phone,
        string? Logo,
        bool IsActive
    );

    public record UpdateOwnerStatusRequest(bool IsActive);
}
