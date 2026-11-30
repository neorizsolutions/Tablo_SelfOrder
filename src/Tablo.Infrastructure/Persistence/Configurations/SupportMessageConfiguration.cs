using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations;

public class SupportMessageConfiguration : IEntityTypeConfiguration<SupportMessage>
{
    public void Configure(EntityTypeBuilder<SupportMessage> builder)
    {
        builder.ToTable("support_messages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.EmailRestaurantName).HasMaxLength(200);
        builder.Property(m => m.EmailNotificationStatus).HasMaxLength(40);
        builder.HasIndex(m => new { m.EmailNotificationPending, m.EmailNotificationNextAttemptUtc });
        builder.Property(m => m.Body).HasMaxLength(4000).IsRequired();
        builder.Property(m => m.SenderName).HasMaxLength(50).IsRequired();
        builder.HasIndex(m => new { m.RestaurantId, m.CreatedUtc, m.Id });
        builder.HasIndex(m => new { m.SenderId, m.ClientMessageId }).IsUnique();
        builder.HasOne(m => m.Restaurant).WithMany().HasForeignKey(m => m.RestaurantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
    }
}
