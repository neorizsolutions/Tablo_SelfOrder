using System;

namespace Tablo.Application.Menu
{
    public record AdjustStockRequest(
        int? NewQuantity = null,
        int? Delta = null,
        string Reason = "Restock",
        string? Notes = null
    );

    public record StockAdjustmentLogResponse(
        Guid Id,
        Guid MenuItemId,
        string ItemName,
        int PreviousQuantity,
        int NewQuantity,
        int Delta,
        string Reason,
        string? Notes,
        string ActorRole,
        DateTime TimestampUtc
    );
}
