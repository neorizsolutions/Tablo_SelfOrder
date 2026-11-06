using System;
using System.Collections.Generic;

namespace Tablo.Application.Reports
{
    public record ReportsSummaryResponse(
        decimal TotalRevenue,
        int TotalOrders,
        int CompletedOrders,
        int PendingOrders,
        IEnumerable<PopularItemDto> PopularItems,
        IEnumerable<PaymentSummaryDto> PaymentSummary,
        IEnumerable<DailySaleDto> DailySales,
        decimal AverageOrderValue,
        int CancelledOrders,
        int TotalItemsSold,
        IEnumerable<CategorySalesDto> CategorySales,
        IEnumerable<OrderStatusDistributionDto> OrderStatusDistribution,
        InventorySummaryDto InventorySummary,
        IEnumerable<InventoryAlertDto> InventoryAlerts,
        IEnumerable<HourlyActivityDto> HourlyActivity,
        decimal CashRevenue = 0,
        decimal OnlineRevenue = 0,
        int CounterOrdersCount = 0,
        int OnlineOrdersCount = 0
    );

    public record PopularItemDto(
        string ItemName,
        int Quantity,
        decimal TotalSales
    );

    public record PaymentSummaryDto(
        string Gateway,
        decimal TotalAmount,
        int Count
    );

    public record DailySaleDto(
        DateTime Date,
        decimal Sales,
        int OrdersCount
    );

    public record CategorySalesDto(
        string CategoryName,
        int QuantitySold,
        decimal Revenue,
        decimal PercentageOfSales
    );

    public record OrderStatusDistributionDto(
        string Status,
        int Count
    );

    public record InventorySummaryDto(
        int TotalStockTrackedItems,
        int AvailableItems,
        int LowStockItems,
        int OutOfStockItems
    );

    public record InventoryAlertDto(
        string ItemName,
        int CurrentAvailableStock,
        int LowStockThreshold,
        string Status
    );

    public record HourlyActivityDto(
        int HourOfDay,
        int OrdersCount
    );
}
