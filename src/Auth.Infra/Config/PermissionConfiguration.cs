using Auth.Domain.Permissions;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Auth.Infra.Config;

internal sealed class PermissionConfiguration : AbstractAuthConfiguration<Permission>
{
    public override void Configure(EntityTypeBuilder<Permission> builder)
    {
        base.Configure(builder);

        builder.ToTable("permissions");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Code).HasMaxLength(PermissionCode.MaxLength).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(Permission.DescriptionMaxLength).IsRequired();

        builder.HasIndex(p => p.Code).IsUnique();
    }
}
