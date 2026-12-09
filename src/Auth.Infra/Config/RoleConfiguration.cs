using Auth.Domain.Roles;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Auth.Infra.Config;

internal sealed class RoleConfiguration : AbstractAuthConfiguration<Role>
{
    public override void Configure(EntityTypeBuilder<Role> builder)
    {
        base.Configure(builder);

        builder.ToTable("roles");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.Name).HasMaxLength(RoleName.MaxLength).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(Role.DescriptionMaxLength).IsRequired();

        builder.HasIndex(r => new { r.TenantId, r.Name }).IsUnique();

        // Permission membership persists via the role_permissions join table.
        // Reconciliation between Role._permissionIds and join rows happens in
        // AuthDbContext.SaveChangesAsync.
        builder.Ignore(r => r.PermissionIds);
    }
}
