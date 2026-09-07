using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class RestaurantTableConfiguration : IEntityTypeConfiguration<RestaurantTable>
    {
        public void Configure(EntityTypeBuilder<RestaurantTable> builder)
        {
            builder.ToTable("restaurant_tables");
            builder.HasKey(t => t.Id);

            builder.Property(t => t.TableNumber)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(t => t.QrToken)
                .IsRequired()
                .HasMaxLength(100);

            // Globally unique public QR Token to prevent collisions
            builder.HasIndex(t => t.QrToken)
                .IsUnique();

            // Table numbers must be unique per restaurant
            builder.HasIndex(t => new { t.RestaurantId, t.TableNumber })
                .IsUnique();

            builder.HasOne(t => t.Restaurant)
                .WithMany()
                .HasForeignKey(t => t.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
