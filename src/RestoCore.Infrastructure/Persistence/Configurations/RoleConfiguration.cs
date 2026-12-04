namespace RestoCore.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoCore.Domain.Entities;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Key).HasMaxLength(80).IsRequired();
        builder.Property(r => r.Name).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(250);
        builder.Property(r => r.Permissions).IsRequired();
        builder.Property(r => r.IsSystem).HasDefaultValue(false).IsRequired();
        builder.Property(r => r.IsTemplate).HasDefaultValue(false).IsRequired();
        builder.Property(r => r.TemplateKey).HasMaxLength(80);

        builder.HasIndex(r => new { r.TenantId, r.Key })
            .IsUnique()
            .HasFilter("\"TenantId\" IS NOT NULL");

        builder.HasIndex(r => r.Key)
            .IsUnique()
            .HasFilter("\"TenantId\" IS NULL AND \"IsTemplate\" = true");

        builder.HasOne(r => r.Tenant)
            .WithMany()
            .HasForeignKey(r => r.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
