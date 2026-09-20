using System;
using System.Collections.Generic;

namespace Tablo.Application.PlatformAdmin
{
    public record PlatformDashboardSummary(
        int TotalRestaurants,
        int ActiveRestaurants,
        int DisabledRestaurants,
        int TodayOrders,
        int TodayPaidOrders,
        decimal TodayRevenue,
        int TotalOrders,
        decimal TotalRevenue,
        IEnumerable<PlatformDashboardRestaurantDto> RecentRestaurants,
        IEnumerable<PlatformDashboardOrderDto> RecentOrders
    );

    public record PlatformDashboardRestaurantDto(
        Guid Id,
        string Name,
        string OwnerUsername,
        DateTime CreatedAtUtc,
        bool IsActive,
        Tablo.Domain.Enums.AccessStatus AccessStatus
    );

    public record PlatformDashboardOrderDto(
        Guid Id,
        string OrderNumber,
        string RestaurantName,
        decimal Total,
        string Status,
        string PaymentStatus,
        DateTime CreatedAtUtc
    );
}
