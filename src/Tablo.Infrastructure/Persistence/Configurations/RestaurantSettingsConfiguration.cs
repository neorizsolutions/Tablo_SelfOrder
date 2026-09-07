using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class RestaurantSettingsConfiguration : IEntityTypeConfiguration<RestaurantSettings>
    {
        public void Configure(EntityTypeBuilder<RestaurantSettings> builder)
        {
            builder.ToTable("restaurant_settings");
            builder.HasKey(s => s.Id);

            builder.Property(s => s.Currency).IsRequired().HasMaxLength(10);
            builder.Property(s => s.Timezone).IsRequired().HasMaxLength(50);
            
            builder.Property(s => s.TaxRate)
                .HasPrecision(5, 2)
                .IsRequired();

            builder.Property(s => s.ServiceChargeRate)
                .HasPrecision(5, 2)
                .IsRequired();

            builder.HasOne(s => s.Restaurant)
                .WithOne(r => r.Settings)
                .HasForeignKey<RestaurantSettings>(s => s.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
