using System;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities
{
    public class OrderItem : BaseEntity
    {
        public Guid OrderId { get; set; }
        public Order Order { get; set; } = null!;

        public Guid MenuItemId { get; set; }
        public MenuItem MenuItem { get; set; } = null!;

        public string ItemName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal LineTotal { get; set; }

        public string? SelectedModifiersJson { get; set; }

        public Guid RestaurantId { get; set; }
    }
}
