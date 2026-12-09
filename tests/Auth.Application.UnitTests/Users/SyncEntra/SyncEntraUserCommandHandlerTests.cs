using Auth.Application.UnitTests.Infrastructure;
using Auth.Application.Users.SyncEntra;
using Auth.Domain.Users;
using SharedKernel;
using Shouldly;

namespace Auth.Application.UnitTests.Users.SyncEntra;

public class SyncEntraUserCommandHandlerTests
{
    [Fact]
    public async Task Should_RecordLoginAndReturnId_WhenUserExistsByEntraOid()
    {
        await using var ctx = TestAuthDbContext.Create();
        var tenantId = Guid.NewGuid();
        var oid = Guid.NewGuid();
        var existing = User.ProvisionFromEntra(TenantId.From(tenantId), EntraObjectId.From(oid), AuthTestValues.Email("user@example.com"), AuthTestValues.DisplayName("Display"));
        ctx.Users.Add(existing);
        await ctx.SaveChangesAsync();

        var handler = new SyncEntraUserCommandHandler(ctx);

        var result = await handler.Handle(
            new SyncEntraUserCommand(tenantId, oid, "user@example.com", "Display"),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(existing.Id.Value);
        existing.LastLoginAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Should_FailDisabled_WhenUserByOidIsInactive()
    {
        await using var ctx = TestAuthDbContext.Create();
        var tenantId = Guid.NewGuid();
        var oid = Guid.NewGuid();
        var existing = User.ProvisionFromEntra(TenantId.From(tenantId), EntraObjectId.From(oid), AuthTestValues.Email("user@example.com"), AuthTestValues.DisplayName("Display"));
        existing.Disable();
        ctx.Users.Add(existing);
        await ctx.SaveChangesAsync();

        var handler = new SyncEntraUserCommandHandler(ctx);

        var result = await handler.Handle(
            new SyncEntraUserCommand(tenantId, oid, "user@example.com", "Display"),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("User.Disabled");
    }

    [Fact]
    public async Task Should_ActivateAndReturnId_WhenPreProvisionedUserMatchesByEmail()
    {
        await using var ctx = TestAuthDbContext.Create();
        var tenantId = Guid.NewGuid();
        var pre = User.PreProvision(TenantId.From(tenantId), AuthTestValues.Email("user@example.com"), AuthTestValues.DisplayName("Old Name"));
        ctx.Users.Add(pre);
        await ctx.SaveChangesAsync();

        var oid = Guid.NewGuid();
        var handler = new SyncEntraUserCommandHandler(ctx);

        var result = await handler.Handle(
            new SyncEntraUserCommand(tenantId, oid, "user@example.com", "New Name"),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(pre.Id.Value);
        pre.IsActive.ShouldBeTrue();
        pre.IsPreProvisioned.ShouldBeFalse();
        pre.EntraOid?.Value.ShouldBe(oid);
        pre.DisplayName.Value.ShouldBe("New Name");
        pre.LastLoginAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Should_FailDisabled_WhenUserByEmailNotPreProvisioned()
    {
        await using var ctx = TestAuthDbContext.Create();
        var tenantId = Guid.NewGuid();
        var existing = User.ProvisionFromEntra(TenantId.From(tenantId), EntraObjectId.From(Guid.NewGuid()), AuthTestValues.Email("user@example.com"), AuthTestValues.DisplayName("Display"));
        existing.Disable();
        ctx.Users.Add(existing);
        await ctx.SaveChangesAsync();

        var handler = new SyncEntraUserCommandHandler(ctx);

        // Different oid -> won't match by oid; will match by email; not pre-provisioned -> Disabled
        var result = await handler.Handle(
            new SyncEntraUserCommand(tenantId, Guid.NewGuid(), "user@example.com", "Display"),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("User.Disabled");
    }

    [Fact]
    public async Task Should_ProvisionAndReturnId_WhenUserNotFound()
    {
        await using var ctx = TestAuthDbContext.Create();
        var tenantId = Guid.NewGuid();
        var oid = Guid.NewGuid();
        var handler = new SyncEntraUserCommandHandler(ctx);

        var result = await handler.Handle(
            new SyncEntraUserCommand(tenantId, oid, "user@example.com", "Display"),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        var stored = await ctx.Users.FindAsync(UserId.From(result.Value));
        stored.ShouldNotBeNull();
        stored.TenantId.Value.ShouldBe(tenantId);
        stored.EntraOid?.Value.ShouldBe(oid);
        stored.Email.Value.ShouldBe("user@example.com");
        stored.DisplayName.Value.ShouldBe("Display");
        stored.IsActive.ShouldBeTrue();
        stored.IsPreProvisioned.ShouldBeFalse();
        stored.LastLoginAt.ShouldNotBeNull();
    }
}
