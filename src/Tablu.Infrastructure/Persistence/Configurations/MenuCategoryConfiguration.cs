using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablu.Domain.Entities;

namespace Tablu.Infrastructure.Persistence.Configurations
{
    public class MenuCategoryConfiguration : IEntityTypeConfiguration<MenuCategory>
    {
        public void Configure(EntityTypeBuilder<MenuCategory> builder)
        {
            builder.ToTable("menu_categories");
            builder.HasKey(c => c.Id);

            builder.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(c => c.Description)
                .HasMaxLength(500);

            // Indexes
            builder.HasIndex(c => c.RestaurantId);
            
            builder.HasIndex(c => new { c.RestaurantId, c.DisplayOrder });
            builder.HasIndex(c => new { c.RestaurantId, c.IsActive });
            
            // Unique Category names within a restaurant
            builder.HasIndex(c => new { c.RestaurantId, c.Name })
                .IsUnique();

            builder.HasOne(c => c.Restaurant)
                .WithMany()
                .HasForeignKey(c => c.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
