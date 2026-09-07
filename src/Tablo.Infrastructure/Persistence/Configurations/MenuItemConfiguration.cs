using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
    {
        public void Configure(EntityTypeBuilder<MenuItem> builder)
        {
            builder.ToTable("menu_items");
            builder.HasKey(i => i.Id);

            builder.Property(i => i.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(i => i.Description)
                .HasMaxLength(1000);

            builder.Property(i => i.Price)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(i => i.Image)
                .HasMaxLength(500);

            // Indexes
            builder.HasIndex(i => i.RestaurantId);
            builder.HasIndex(i => i.MenuCategoryId);
            
            builder.HasIndex(i => new { i.MenuCategoryId, i.DisplayOrder });
            builder.HasIndex(i => new { i.RestaurantId, i.IsActive });

            // Unique item names within a category
            builder.HasIndex(i => new { i.MenuCategoryId, i.Name })
                .IsUnique();

            builder.HasOne(i => i.Category)
                .WithMany(c => c.Items)
                .HasForeignKey(i => i.MenuCategoryId)
                .OnDelete(DeleteBehavior.Restrict); // Prevent silent deletes of category containing items

            builder.HasOne(i => i.Restaurant)
                .WithMany()
                .HasForeignKey(i => i.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
