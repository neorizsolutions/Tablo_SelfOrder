using System.Collections.Generic;

namespace Tablo.Application.PlatformAdmin
{
    public record CreatePlatformRestaurantRequest(
        string RestaurantName,
        string OwnerUsername,
        string OwnerEmail,
        string OwnerPassword,
        List<string>? EnabledModules = null,
        decimal? AnnualSubscriptionAmount = null
    );

    public record UpdatePlatformRestaurantRequest(
        string Name,
        string? Address,
        string? Phone,
        string? Logo,
        bool IsActive,
        List<string>? EnabledModules = null
    );

    public record UpdateOwnerStatusRequest(bool IsActive);

    public record UpdateAccessStatusRequest(string? Reason = null);
}
