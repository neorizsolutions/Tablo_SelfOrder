using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class RestaurantModuleConfiguration : IEntityTypeConfiguration<RestaurantModule>
    {
        public void Configure(EntityTypeBuilder<RestaurantModule> builder)
        {
            builder.ToTable("restaurant_modules");
            builder.HasKey(m => m.Id);

            builder.Property(m => m.ModuleKey)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(m => m.IsEnabled)
                .IsRequired();

            builder.Property(m => m.OverrideState)
                .IsRequired()
                .HasDefaultValue(ModuleOverrideState.Default);

            builder.HasIndex(m => m.RestaurantId);

            builder.HasIndex(m => new { m.RestaurantId, m.ModuleKey })
                .IsUnique();

            builder.HasOne(m => m.Restaurant)
                .WithMany(r => r.Modules)
                .HasForeignKey(m => m.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
