using Auth.Domain.Roles;
using SharedKernel;

namespace Auth.Domain.Groups;

public sealed class Group : Entity, ITenantOwned
{
    public const int DescriptionMaxLength = 2000;

    private readonly HashSet<RoleId> _roleIds = [];

    private Group()
    {
    }

    public GroupId Id { get; private set; }

    public TenantId TenantId { get; private set; }

    public GroupName Name { get; private set; } = null!;

    public string Description { get; private set; } = string.Empty;

    public EntraGroupId? EntraGroupId { get; private set; }

    public IReadOnlyCollection<RoleId> RoleIds => _roleIds;

    public static Group Create(TenantId tenantId, GroupName name, string description)
    {
        var group = new Group
        {
            Id = GroupId.New(),
            TenantId = tenantId,
            Name = name,
            Description = description,
        };

        group.MarkCreated();

        return group;
    }

    public void LinkEntraGroup(EntraGroupId entraGroupId) => EntraGroupId = entraGroupId;

    public void UnlinkEntraGroup() => EntraGroupId = null;

    public void UpdateDetails(GroupName name, string description, EntraGroupId? entraGroupId)
    {
        Name = name;
        Description = description;
        EntraGroupId = entraGroupId;
    }

    public void AssignRole(RoleId roleId) => _roleIds.Add(roleId);

    public void RevokeRole(RoleId roleId) => _roleIds.Remove(roleId);
}
