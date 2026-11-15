using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class RestaurantConfiguration : IEntityTypeConfiguration<Restaurant>
    {
        public void Configure(EntityTypeBuilder<Restaurant> builder)
        {
            builder.ToTable("restaurants");
            builder.HasKey(r => r.Id);
            builder.Property(r => r.Name).IsRequired().HasMaxLength(100);
            builder.Property(r => r.Address).HasMaxLength(200);
            builder.Property(r => r.Phone).HasMaxLength(20);
            builder.Property(r => r.Logo).HasMaxLength(500);
            builder.Property(r => r.MenuPrimaryColor).HasDefaultValue("#008a3b");
            builder.Property(r => r.MenuAccentColor).HasDefaultValue("#006b2e");
            builder.Property(r => r.QrToken).IsRequired().HasMaxLength(100);
            builder.HasIndex(r => r.QrToken).IsUnique();
        }
    }
}
