using System;
using System.Collections.Generic;
using Tablu.Domain.Common;

namespace Tablu.Domain.Entities
{
    public class MenuCategory : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;

        public Guid RestaurantId { get; set; }
        public Restaurant Restaurant { get; set; } = null!;

        public ICollection<MenuItem> Items { get; set; } = new List<MenuItem>();
    }
}
