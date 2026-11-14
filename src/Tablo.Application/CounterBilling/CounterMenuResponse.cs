using System;
using System.Collections.Generic;

namespace Tablo.Application.CounterBilling
{
    public class CounterMenuResponse
    {
        public string RestaurantName { get; set; } = string.Empty;
        public string Currency { get; set; } = "INR";
        public decimal TaxRate { get; set; }
        public bool TaxEnabled { get; set; }
        public decimal ServiceChargeRate { get; set; }
        public bool ServiceChargeEnabled { get; set; }
        public List<CounterCategoryDto> Categories { get; set; } = new();
    }

    public class CounterCategoryDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public List<CounterItemDto> Items { get; set; } = new();
    }

    public class CounterItemDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsAvailable { get; set; }
        public bool StockTrackingEnabled { get; set; }
        public int? StockQuantity { get; set; }
        public int? AvailableStock { get; set; }
        public int DisplayOrder { get; set; }
        public List<CounterModifierDto> Modifiers { get; set; } = new();
    }

    public class CounterModifierDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
    }
}

