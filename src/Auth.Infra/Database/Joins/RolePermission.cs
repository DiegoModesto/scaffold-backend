using Auth.Domain.Permissions;
using Auth.Domain.Roles;

namespace Auth.Infra.Database.Joins;

internal sealed class RolePermission
{
    public RoleId RoleId { get; init; }
    public PermissionId PermissionId { get; init; }
}
