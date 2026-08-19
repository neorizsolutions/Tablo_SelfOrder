using System;
using Tablu.Domain.Common;

namespace Tablu.Domain.Entities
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

        public Guid RestaurantId { get; set; }
    }
}
