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
        IEnumerable<DailySaleDto> DailySales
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
}
