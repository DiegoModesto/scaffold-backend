using Auth.Domain.Permissions;
using SharedKernel;

namespace Auth.Domain.Roles;

public sealed class Role : Entity, ITenantOwned
{
    public const int DescriptionMaxLength = 2000;

    private readonly HashSet<PermissionId> _permissionIds = [];

    private Role()
    {
    }

    public RoleId Id { get; private set; }

    public TenantId TenantId { get; private set; }

    public RoleName Name { get; private set; } = null!;

    public string Description { get; private set; } = string.Empty;

    public IReadOnlyCollection<PermissionId> PermissionIds => _permissionIds;

    public static Role Create(TenantId tenantId, RoleName name, string description)
    {
        var role = new Role
        {
            Id = RoleId.New(),
            TenantId = tenantId,
            Name = name,
            Description = description,
        };

        role.MarkCreated();

        return role;
    }

    public void AssignPermission(PermissionId permissionId) => _permissionIds.Add(permissionId);

    public void RevokePermission(PermissionId permissionId) => _permissionIds.Remove(permissionId);

    public void UpdateDetails(RoleName name, string description)
    {
        Name = name;
        Description = description;
    }
}
