using System;

namespace Tablo.Application.Common.Models
{
    public record InventoryAvailabilityChangedEvent(
        Guid RestaurantId,
        Guid MenuItemId,
        int AvailableStock,
        IEnumerable<PendingReservation> PendingReservations
    );

    public record PendingReservation(int Quantity, DateTime ExpiresAtUtc);
}
