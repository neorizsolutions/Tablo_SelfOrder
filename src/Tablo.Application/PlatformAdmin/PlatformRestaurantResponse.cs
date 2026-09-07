using System;

namespace Tablo.Application.PlatformAdmin
{
    public record PlatformRestaurantResponse(
        Guid Id,
        string Name,
        string? Address,
        string? Phone,
        string? Logo,
        bool IsActive,
        string OwnerUsername,
        string OwnerEmail,
        DateTime CreatedAtUtc,
        bool HasPaymentConfigured,
        int MenuItemsCount,
        int OrdersCount
    );
}
