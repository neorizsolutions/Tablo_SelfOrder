using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class StockReservationConfiguration : IEntityTypeConfiguration<StockReservation>
    {
        public void Configure(EntityTypeBuilder<StockReservation> builder)
        {
            // Add a composite index on MenuItemId and ExpiresAtUtc to support
            // the frequent query: .Where(r => r.MenuItemId == X && r.ExpiresAtUtc > Y)
            builder.HasIndex(r => new { r.MenuItemId, r.ExpiresAtUtc });
        }
    }
}
