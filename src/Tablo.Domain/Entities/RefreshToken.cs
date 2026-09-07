using System;
using Tablo.Domain.Common;

namespace Tablo.Domain.Entities
{
    public class RefreshToken : BaseEntity
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiryTime { get; set; }
        public bool IsRevoked { get; set; }
        public string? CreatedByIp { get; set; }
        public string? RevokedByIp { get; set; }
        
        public Guid EmployeeId { get; set; }
        public Employee Employee { get; set; } = null!;
        
        public Guid? RestaurantId { get; set; }
        public Restaurant? Restaurant { get; set; }
    }
}
