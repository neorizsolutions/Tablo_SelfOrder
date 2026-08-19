using System;
using System.Collections.Generic;
using Tablu.Domain.Common;

namespace Tablu.Domain.Entities
{
    public class Restaurant : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        
        // Navigation properties
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();
        public ICollection<Role> Roles { get; set; } = new List<Role>();
    }
}
