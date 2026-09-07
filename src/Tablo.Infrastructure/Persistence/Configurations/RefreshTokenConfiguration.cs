using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tablo.Domain.Entities;

namespace Tablo.Infrastructure.Persistence.Configurations
{
    public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.ToTable("refresh_tokens");
            builder.HasKey(rt => rt.Id);
            builder.Property(rt => rt.Token).IsRequired().HasMaxLength(200);
            
            builder.HasIndex(rt => rt.Token).IsUnique();

            builder.HasOne(rt => rt.Employee)
                .WithMany(e => e.RefreshTokens)
                .HasForeignKey(rt => rt.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
                
            builder.HasOne(rt => rt.Restaurant)
                .WithMany()
                .HasForeignKey(rt => rt.RestaurantId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
