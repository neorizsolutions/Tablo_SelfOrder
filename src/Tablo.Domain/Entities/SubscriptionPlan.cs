using System;
using System.Collections.Generic;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities
{
    public class SubscriptionPlan : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal? AnnualPrice { get; set; }
        public string Currency { get; set; } = "INR";
        public bool IsActive { get; set; } = true;
        public bool IsPublic { get; set; } = true;
        public bool IsRecommended { get; set; } = false;
        public int DisplayOrder { get; set; } = 0;

        // Navigation properties
        public ICollection<SubscriptionPlanModule> Modules { get; set; } = new List<SubscriptionPlanModule>();
        public ICollection<Restaurant> Restaurants { get; set; } = new List<Restaurant>();
    }

    public class SubscriptionPlanModule : BaseEntity
    {
        public Guid PlanId { get; set; }
        public SubscriptionPlan Plan { get; set; } = null!;

        public string ModuleKey { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
    }
}

