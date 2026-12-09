using Auth.Application.UnitTests.Infrastructure;
using Auth.Domain.Groups;
using Auth.Domain.Permissions;
using Auth.Domain.Roles;
using Auth.Domain.Users;
using Auth.Infra.Database;
using Auth.Infra.Identity;
using SharedKernel;
using Shouldly;

namespace Auth.Application.UnitTests.Identity;

public sealed class PermissionResolverTests
{
    [Fact]
    public async Task Should_FailNotFound_WhenUserMissing()
    {
        await using AuthDbContext db = TestAuthDbContext.CreateProduction();

        var resolver = new PermissionResolver(db);

        var result = await resolver.ResolveAsync(TenantId.New(), UserId.New(), CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("User.NotFound");
    }

    [Fact]
    public async Task Should_FailNotFound_WhenUserDisabled()
    {
        await using AuthDbContext db = TestAuthDbContext.CreateProduction();
        Guid tenantId = Guid.NewGuid();
        User user = User.ProvisionFromEntra(TenantId.From(tenantId), EntraObjectId.From(Guid.NewGuid()), AuthTestValues.Email("a@b.com"), AuthTestValues.DisplayName("A"));
        user.Disable();
        db.Users.Add(user);
        await db.SaveChangesAsync(CancellationToken.None);

        var resolver = new PermissionResolver(db);

        var result = await resolver.ResolveAsync(TenantId.From(tenantId), user.Id, CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("User.NotFound");
    }

    [Fact]
    public async Task Should_ReturnPermissionsFromDirectRolesOnly()
    {
        await using AuthDbContext db = TestAuthDbContext.CreateProduction();
        Guid tenantId = Guid.NewGuid();

        Permission read = Permission.Create(AuthTestValues.PermissionCode("orders.read"), "Read orders");
        db.Permissions.Add(read);

        Role role = Role.Create(TenantId.From(tenantId), AuthTestValues.RoleName("Reader"), "Reader");
        role.AssignPermission(read.Id);
        db.Roles.Add(role);

        User user = User.ProvisionFromEntra(TenantId.From(tenantId), EntraObjectId.From(Guid.NewGuid()), AuthTestValues.Email("a@b.com"), AuthTestValues.DisplayName("A"));
        user.AssignRole(role.Id);
        db.Users.Add(user);

        await db.SaveChangesAsync(CancellationToken.None);

        var resolver = new PermissionResolver(db);

        var result = await resolver.ResolveAsync(TenantId.From(tenantId), user.Id, CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Select(c => c.Value).ShouldBe(["orders.read"]);
    }

    [Fact]
    public async Task Should_ReturnPermissionsFromGroupRolesOnly()
    {
        await using AuthDbContext db = TestAuthDbContext.CreateProduction();
        Guid tenantId = Guid.NewGuid();

        Permission write = Permission.Create(AuthTestValues.PermissionCode("orders.write"), "Write orders");
        db.Permissions.Add(write);

        Role role = Role.Create(TenantId.From(tenantId), AuthTestValues.RoleName("Writer"), "Writer");
        role.AssignPermission(write.Id);
        db.Roles.Add(role);

        Group group = Group.Create(TenantId.From(tenantId), AuthTestValues.GroupName("Writers"), "Writers");
        group.AssignRole(role.Id);
        db.Groups.Add(group);

        User user = User.ProvisionFromEntra(TenantId.From(tenantId), EntraObjectId.From(Guid.NewGuid()), AuthTestValues.Email("a@b.com"), AuthTestValues.DisplayName("A"));
        user.AddToGroup(group.Id);
        db.Users.Add(user);

        await db.SaveChangesAsync(CancellationToken.None);

        var resolver = new PermissionResolver(db);

        var result = await resolver.ResolveAsync(TenantId.From(tenantId), user.Id, CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Select(c => c.Value).ShouldBe(["orders.write"]);
    }

    [Fact]
    public async Task Should_DeduplicatePermissionsFromBothSources()
    {
        await using AuthDbContext db = TestAuthDbContext.CreateProduction();
        Guid tenantId = Guid.NewGuid();

        Permission read = Permission.Create(AuthTestValues.PermissionCode("orders.read"), "Read orders");
        Permission write = Permission.Create(AuthTestValues.PermissionCode("orders.write"), "Write orders");
        db.Permissions.AddRange(read, write);

        Role directRole = Role.Create(TenantId.From(tenantId), AuthTestValues.RoleName("Direct"), "Direct");
        directRole.AssignPermission(read.Id);
        directRole.AssignPermission(write.Id);

        Role groupRole = Role.Create(TenantId.From(tenantId), AuthTestValues.RoleName("ViaGroup"), "ViaGroup");
        groupRole.AssignPermission(read.Id);
        db.Roles.AddRange(directRole, groupRole);

        Group group = Group.Create(TenantId.From(tenantId), AuthTestValues.GroupName("Group"), "Group");
        group.AssignRole(groupRole.Id);
        db.Groups.Add(group);

        User user = User.ProvisionFromEntra(TenantId.From(tenantId), EntraObjectId.From(Guid.NewGuid()), AuthTestValues.Email("a@b.com"), AuthTestValues.DisplayName("A"));
        user.AssignRole(directRole.Id);
        user.AddToGroup(group.Id);
        db.Users.Add(user);

        await db.SaveChangesAsync(CancellationToken.None);

        var resolver = new PermissionResolver(db);

        var result = await resolver.ResolveAsync(TenantId.From(tenantId), user.Id, CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Count.ShouldBe(2);
        result.Value.Select(c => c.Value).ShouldContain("orders.read");
        result.Value.Select(c => c.Value).ShouldContain("orders.write");
    }
}
