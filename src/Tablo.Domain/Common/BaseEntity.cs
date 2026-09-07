using System;

namespace Tablo.Domain.Common
{
    public abstract class BaseEntity
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
        public DateTime? LastModifiedUtc { get; set; }
    }
}
