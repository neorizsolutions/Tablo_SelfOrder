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
        IEnumerable<PlatformDashboardOrderDto> RecentOrders,
        int BlockedRestaurants = 0,
        int ExpiringSoonSubscriptions = 0,
        int ExpiredSubscriptions = 0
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
