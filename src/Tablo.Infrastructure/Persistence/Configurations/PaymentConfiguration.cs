using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
    {
        public void Configure(EntityTypeBuilder<Payment> builder)
        {
            builder.ToTable("payments");
            builder.HasKey(p => p.Id);

            builder.Property(p => p.TransactionId)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(p => p.Gateway)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(p => p.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            builder.Property(p => p.AmountTendered)
                .HasPrecision(18, 2);

            builder.Property(p => p.ChangeGiven)
                .HasPrecision(18, 2);

            builder.Property(p => p.Currency)
                .IsRequired()
                .HasMaxLength(10);

            builder.Property(p => p.Status)
                .IsRequired()
                .HasConversion<int>();

            builder.Property(p => p.RawWebhookData)
                .HasMaxLength(4000);

            builder.Property(p => p.FailureReason)
                .HasMaxLength(500);

            // Indexes
            builder.HasIndex(p => p.OrderId);
            builder.HasIndex(p => p.RestaurantId);
            builder.HasIndex(p => p.TransactionId);
            builder.HasIndex(p => new { p.RestaurantId, p.TransactionId }).IsUnique();

            // Relationships
            builder.HasOne(p => p.Order)
                .WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(p => p.Cashier)
                .WithMany()
                .HasForeignKey(p => p.CashierId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            builder.HasOne(p => p.Restaurant)
                .WithMany()
                .HasForeignKey(p => p.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
