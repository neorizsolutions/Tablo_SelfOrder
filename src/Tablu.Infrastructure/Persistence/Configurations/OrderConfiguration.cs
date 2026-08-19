using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablu.Domain.Entities;

namespace Tablu.Infrastructure.Persistence.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> builder)
        {
            builder.ToTable("orders");
            builder.HasKey(o => o.Id);

            builder.Property(o => o.OrderNumber)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(o => o.PublicOrderToken)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasIndex(o => o.PublicOrderToken)
                .IsUnique();

            builder.Property(o => o.Status)
                .IsRequired()
                .HasConversion<int>(); // Persist enum as integer

            builder.Property(o => o.Subtotal)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(o => o.Discount)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(o => o.Tax)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(o => o.ServiceCharge)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(o => o.Total)
                .HasPrecision(18, 2)
                .IsRequired();

            // Indexes
            builder.HasIndex(o => o.RestaurantId);
            builder.HasIndex(o => new { o.RestaurantId, o.Status });
            builder.HasIndex(o => new { o.RestaurantId, o.CreatedUtc });
            builder.HasIndex(o => o.RestaurantTableId);

            // Unique OrderNumber per Restaurant
            builder.HasIndex(o => new { o.RestaurantId, o.OrderNumber })
                .IsUnique();

            // Table Relationship (Restrict deletion to preserve order history)
            builder.HasOne(o => o.Table)
                .WithMany()
                .HasForeignKey(o => o.RestaurantTableId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(o => o.Restaurant)
                .WithMany()
                .HasForeignKey(o => o.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(o => o.Items)
                .WithOne(i => i.Order)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
