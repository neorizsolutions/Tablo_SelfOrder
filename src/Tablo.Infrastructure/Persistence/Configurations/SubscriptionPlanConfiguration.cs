using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class SubscriptionPlanConfiguration : IEntityTypeConfiguration<SubscriptionPlan>
    {
        public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
        {
            builder.HasKey(p => p.Id);
            builder.Property(p => p.Name).HasMaxLength(150).IsRequired();
            builder.Property(p => p.Slug).HasMaxLength(100).IsRequired();
            builder.HasIndex(p => p.Slug).IsUnique();
            builder.Property(p => p.AnnualPrice).HasPrecision(18, 2);
            builder.Property(p => p.Currency).HasMaxLength(10).IsRequired().HasDefaultValue("INR");

            builder.HasMany(p => p.Modules)
                .WithOne(m => m.Plan)
                .HasForeignKey(m => m.PlanId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasMany(p => p.Restaurants)
                .WithOne(r => r.Plan)
                .HasForeignKey(r => r.PlanId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }

    public class SubscriptionPlanModuleConfiguration : IEntityTypeConfiguration<SubscriptionPlanModule>
    {
        public void Configure(EntityTypeBuilder<SubscriptionPlanModule> builder)
        {
            builder.HasKey(m => m.Id);
            builder.Property(m => m.ModuleKey).HasMaxLength(100).IsRequired();
            builder.HasIndex(m => new { m.PlanId, m.ModuleKey }).IsUnique();
        }
    }
}

