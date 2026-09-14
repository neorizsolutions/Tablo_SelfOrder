using System;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities
{
    public class MenuItem : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string? Image { get; set; }
        public bool IsAvailable { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public int DisplayOrder { get; set; } = 0;
        public bool StockTrackingEnabled { get; set; } = false;
        public int? StockQuantity { get; set; }
        public int? LowStockThreshold { get; set; }

        public Guid MenuCategoryId { get; set; }
        public MenuCategory Category { get; set; } = null!;

        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;

        public ICollection<MenuItemModifier> Modifiers { get; set; } = new List<MenuItemModifier>();
    }
}
