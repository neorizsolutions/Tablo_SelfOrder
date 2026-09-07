using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class MenuItemModifierConfiguration : IEntityTypeConfiguration<MenuItemModifier>
    {
        public void Configure(EntityTypeBuilder<MenuItemModifier> builder)
        {
            builder.ToTable("menu_item_modifiers");
            builder.HasKey(m => m.Id);

            builder.Property(m => m.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(m => m.Price)
                .HasPrecision(18, 2)
                .IsRequired();

            // Indexes
            builder.HasIndex(m => m.MenuItemId);
            builder.HasIndex(m => m.RestaurantId);

            // Relationships
            builder.HasOne(m => m.MenuItem)
                .WithMany(mi => mi.Modifiers)
                .HasForeignKey(m => m.MenuItemId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
