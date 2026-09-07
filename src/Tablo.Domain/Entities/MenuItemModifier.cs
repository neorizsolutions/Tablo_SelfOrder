using System;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities
{
    public class MenuItemModifier : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public bool IsActive { get; set; } = true;

        public Guid MenuItemId { get; set; }
        public MenuItem MenuItem { get; set; } = null!;

        public Guid RestaurantId { get; set; }
    }
}
