using System;
using System.Collections.Generic;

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
        Tablo.Domain.Enums.AccessStatus AccessStatus,
        IReadOnlyList<string> EnabledModules,
        string? PlanName = null,
        DateTime? SubscriptionStartUtc = null,
        DateTime? SubscriptionEndUtc = null,
        bool HasQrCode = false,
        decimal? AnnualSubscriptionAmount = null,
        bool CustomMenuThemeEnabled = false
    );
}
