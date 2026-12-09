using SharedKernel;

namespace Auth.Domain.Permissions;

public sealed class Permission : Entity
{
    public const int DescriptionMaxLength = 500;

    private Permission()
    {
    }

    public PermissionId Id { get; private set; }

    public PermissionCode Code { get; private set; } = null!;

    public string Description { get; private set; } = string.Empty;

    public static Permission Create(PermissionCode code, string description)
    {
        var permission = new Permission
        {
            Id = PermissionId.New(),
            Code = code,
            Description = description,
        };

        permission.MarkCreated();

        return permission;
    }
}
