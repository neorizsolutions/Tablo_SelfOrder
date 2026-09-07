using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> builder)
        {
            builder.ToTable("order_items");
            builder.HasKey(oi => oi.Id);

            builder.Property(oi => oi.ItemName)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(oi => oi.UnitPrice)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(oi => oi.LineTotal)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(oi => oi.Quantity)
                .IsRequired();

            // Indexes
            builder.HasIndex(oi => oi.RestaurantId);
            builder.HasIndex(oi => oi.OrderId);
            builder.HasIndex(oi => oi.MenuItemId);

            // MenuItem relationship (Restrict delete so that archiving/deleting item does not destroy order records)
            builder.HasOne(oi => oi.MenuItem)
                .WithMany()
                .HasForeignKey(oi => oi.MenuItemId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
