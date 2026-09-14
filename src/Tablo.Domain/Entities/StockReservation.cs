using System;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities
{
    public class StockReservation : BaseEntity
    {
        public Guid MenuItemId { get; set; }
        public MenuItem MenuItem { get; set; } = null!;

        public Guid? OrderId { get; set; }
        public Order? Order { get; set; }

        public string? SessionToken { get; set; }

        public int Quantity { get; set; }

        public DateTime ExpiresAtUtc { get; set; }
    }
}
