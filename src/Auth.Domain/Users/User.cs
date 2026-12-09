using Auth.Domain.Common;
using Auth.Domain.Groups;
using Auth.Domain.Roles;
using SharedKernel;

namespace Auth.Domain.Users;

public sealed class User : Entity, ITenantOwned
{
    private readonly HashSet<RoleId> _roleIds = [];
    private readonly HashSet<GroupId> _groupIds = [];

    private User()
    {
    }

    public UserId Id { get; private set; }

    public TenantId TenantId { get; private set; }

    public EntraObjectId? EntraOid { get; private set; }

    public Email Email { get; private set; } = null!;

    public DisplayName DisplayName { get; private set; } = null!;

    public Email? NetSuiteEmail { get; private set; }

    public bool IsActive { get; private set; }

    public bool IsPreProvisioned { get; private set; }

    public DateTimeOffset? LastLoginAt { get; private set; }

    public IReadOnlyCollection<RoleId> RoleIds => _roleIds;

    public IReadOnlyCollection<GroupId> GroupIds => _groupIds;

    public static User ProvisionFromEntra(TenantId tenantId, EntraObjectId entraOid, Email email, DisplayName displayName)
    {
        var user = new User
        {
            Id = UserId.New(),
            TenantId = tenantId,
            EntraOid = entraOid,
            Email = email,
            DisplayName = displayName,
            IsActive = true,
            IsPreProvisioned = false,
        };

        user.MarkCreated();

        return user;
    }

    public static User PreProvision(TenantId tenantId, Email email, DisplayName displayName)
    {
        var user = new User
        {
            Id = UserId.New(),
            TenantId = tenantId,
            EntraOid = null,
            Email = email,
            DisplayName = displayName,
            IsActive = false,
            IsPreProvisioned = true,
        };

        user.MarkCreated();

        return user;
    }

    public void ActivateFromEntra(EntraObjectId entraOid, DisplayName displayName)
    {
        EntraOid = entraOid;
        DisplayName = displayName;
        IsActive = true;
        IsPreProvisioned = false;
    }

    public void Disable() => IsActive = false;

    public void Enable() => IsActive = true;

    public void SetNetSuiteEmail(Email? netSuiteEmail) => NetSuiteEmail = netSuiteEmail;

    public void RecordLogin() => LastLoginAt = DateTimeOffset.UtcNow;

    public void AssignRole(RoleId roleId) => _roleIds.Add(roleId);

    public void RevokeRole(RoleId roleId) => _roleIds.Remove(roleId);

    public void AddToGroup(GroupId groupId) => _groupIds.Add(groupId);

    public void RemoveFromGroup(GroupId groupId) => _groupIds.Remove(groupId);
}
