using Auth.Domain.Groups;
using Auth.Domain.Roles;
using Auth.Domain.Users;
using SharedKernel;
using Shouldly;

namespace Auth.Domain.UnitTests.Users;

public sealed class UserTests
{
    [Fact]
    public void ProvisionFromEntra_ShouldCreateActiveUserBoundToTenant()
    {
        Guid tenantId = Guid.NewGuid();
        Guid entraOid = Guid.NewGuid();

        User user = User.ProvisionFromEntra(TenantId.From(tenantId), EntraObjectId.From(entraOid), AuthTestValues.Email("alice@acme.com"), AuthTestValues.DisplayName("Alice"));

        user.Id.Value.ShouldNotBe(Guid.Empty);
        user.TenantId.Value.ShouldBe(tenantId);
        user.EntraOid?.Value.ShouldBe(entraOid);
        user.Email.Value.ShouldBe("alice@acme.com");
        user.DisplayName.Value.ShouldBe("Alice");
        user.IsActive.ShouldBeTrue();
        user.IsPreProvisioned.ShouldBeFalse();
    }

    [Fact]
    public void PreProvision_ShouldCreateInactiveUserUntilFirstLogin()
    {
        Guid tenantId = Guid.NewGuid();

        User user = User.PreProvision(TenantId.From(tenantId), AuthTestValues.Email("bob@acme.com"), AuthTestValues.DisplayName("Bob"));

        user.TenantId.Value.ShouldBe(tenantId);
        user.EntraOid.ShouldBeNull();
        user.IsActive.ShouldBeFalse();
        user.IsPreProvisioned.ShouldBeTrue();
    }

    [Fact]
    public void ActivateFromEntra_ShouldBindEntraOidAndActivate()
    {
        User user = User.PreProvision(TenantId.New(), AuthTestValues.Email("bob@acme.com"), AuthTestValues.DisplayName("Bob"));
        Guid entraOid = Guid.NewGuid();

        user.ActivateFromEntra(EntraObjectId.From(entraOid), AuthTestValues.DisplayName("Bob Smith"));

        user.EntraOid?.Value.ShouldBe(entraOid);
        user.DisplayName.Value.ShouldBe("Bob Smith");
        user.IsActive.ShouldBeTrue();
        user.IsPreProvisioned.ShouldBeFalse();
    }

    [Fact]
    public void Disable_ShouldSetIsActiveFalse()
    {
        User user = User.ProvisionFromEntra(TenantId.New(), EntraObjectId.From(Guid.NewGuid()), AuthTestValues.Email("a@b.com"), AuthTestValues.DisplayName("A"));

        user.Disable();

        user.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void AssignRole_ShouldBeIdempotent()
    {
        User user = User.ProvisionFromEntra(TenantId.New(), EntraObjectId.From(Guid.NewGuid()), AuthTestValues.Email("a@b.com"), AuthTestValues.DisplayName("A"));
        Guid roleId = Guid.NewGuid();

        user.AssignRole(RoleId.From(roleId));
        user.AssignRole(RoleId.From(roleId));

        user.RoleIds.Count.ShouldBe(1);
        user.RoleIds.ShouldContain(RoleId.From(roleId));
    }

    [Fact]
    public void RevokeRole_ShouldRemoveRole()
    {
        User user = User.ProvisionFromEntra(TenantId.New(), EntraObjectId.From(Guid.NewGuid()), AuthTestValues.Email("a@b.com"), AuthTestValues.DisplayName("A"));
        Guid roleId = Guid.NewGuid();
        user.AssignRole(RoleId.From(roleId));

        user.RevokeRole(RoleId.From(roleId));

        user.RoleIds.ShouldBeEmpty();
    }

    [Fact]
    public void AddToGroup_ShouldBeIdempotent()
    {
        User user = User.ProvisionFromEntra(TenantId.New(), EntraObjectId.From(Guid.NewGuid()), AuthTestValues.Email("a@b.com"), AuthTestValues.DisplayName("A"));
        Guid groupId = Guid.NewGuid();

        user.AddToGroup(GroupId.From(groupId));
        user.AddToGroup(GroupId.From(groupId));

        user.GroupIds.Count.ShouldBe(1);
        user.GroupIds.ShouldContain(GroupId.From(groupId));
    }

    [Fact]
    public void RemoveFromGroup_ShouldRemoveGroup()
    {
        User user = User.ProvisionFromEntra(TenantId.New(), EntraObjectId.From(Guid.NewGuid()), AuthTestValues.Email("a@b.com"), AuthTestValues.DisplayName("A"));
        Guid groupId = Guid.NewGuid();
        user.AddToGroup(GroupId.From(groupId));

        user.RemoveFromGroup(GroupId.From(groupId));

        user.GroupIds.ShouldBeEmpty();
    }
}
