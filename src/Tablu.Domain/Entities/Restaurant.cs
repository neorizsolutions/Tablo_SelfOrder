using System;
using System.Collections.Generic;
using Tablu.Domain.Common;

namespace Tablu.Domain.Entities
{
    public class Restaurant : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string? Phone { get; set; }
        public string? Logo { get; set; }
        
        // Navigation properties
        public RestaurantSettings? Settings { get; set; }
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
        public ICollection<Role> Roles { get; set; } = new List<Role>();
    }
}
