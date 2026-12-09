using Auth.Domain.Permissions;
using Auth.Domain.Roles;
using SharedKernel;
using Shouldly;

namespace Auth.Domain.UnitTests.Roles;

public sealed class RoleTests
{
    [Fact]
    public void AssignPermission_AddsOnce()
    {
        Role role = Role.Create(TenantId.New(), AuthTestValues.RoleName("Admin"), "Administrator");
        Guid permissionId = Guid.NewGuid();

        role.AssignPermission(PermissionId.From(permissionId));
        role.AssignPermission(PermissionId.From(permissionId));

        role.PermissionIds.Count.ShouldBe(1);
        role.PermissionIds.ShouldContain(PermissionId.From(permissionId));
    }

    [Fact]
    public void RevokePermission_Removes()
    {
        Role role = Role.Create(TenantId.New(), AuthTestValues.RoleName("Admin"), "Administrator");
        Guid permissionId = Guid.NewGuid();
        role.AssignPermission(PermissionId.From(permissionId));

        role.RevokePermission(PermissionId.From(permissionId));

        role.PermissionIds.ShouldBeEmpty();
    }

    [Fact]
    public void UpdateDetails_UpdatesNameAndDescription()
    {
        Role role = Role.Create(TenantId.New(), AuthTestValues.RoleName("Old"), "Old desc");

        role.UpdateDetails(AuthTestValues.RoleName("New"), "New desc");

        role.Name.Value.ShouldBe("New");
        role.Description.ShouldBe("New desc");
    }

    [Fact]
    public void Delete_SetsIsDeleted()
    {
        Role role = Role.Create(TenantId.New(), AuthTestValues.RoleName("Admin"), "Admin");

        role.MarkDeleted();

        role.IsDeleted.ShouldBeTrue();
        role.DeletedAt.ShouldNotBeNull();
    }
}
