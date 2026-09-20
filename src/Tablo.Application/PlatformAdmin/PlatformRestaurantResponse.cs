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
        bool OwnerIsActive,
        DateTime CreatedAtUtc,
        bool HasPaymentConfigured,
        int MenuItemsCount,
        int OrdersCount,
        Tablo.Domain.Enums.AccessStatus AccessStatus
    );
}
