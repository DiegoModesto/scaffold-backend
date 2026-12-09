using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Roles;
using Auth.Infra.Database;
using Microsoft.EntityFrameworkCore;
using SharedKernel;
using Shouldly;

namespace Auth.API.IntegrationTests.Database;

/// <summary>
/// Characterization test for <c>AuthDbContext.EnforceTenantGuard</c>. If a refactor changes the
/// CLR type of TenantId without updating the guard, the guard degrades to a silent no-op and
/// cross-tenant writes stop being blocked; THIS TEST IS THE ONLY THING THAT GOES RED.
/// Do not delete or weaken it.
/// </summary>
public class AuthDbContextTenantGuardTests
{
    private sealed class FixedTenantContext(Guid tenantId) : ITenantContext
    {
        public TenantId TenantId { get; } = TenantId.From(tenantId);

        public bool HasTenant => true;
    }

    private static AuthDbContext CreateContext(Guid ambientTenantId) =>
        new(
            new DbContextOptionsBuilder<AuthDbContext>()
                .UseInMemoryDatabase($"tenant-guard-{Guid.NewGuid()}")
                .Options,
            new FixedTenantContext(ambientTenantId));

    [Fact]
    public async Task SaveChanges_Should_Throw_WhenEntityBelongsToAnotherTenant()
    {
        await using AuthDbContext context = CreateContext(Guid.NewGuid());
        context.Roles.Add(Role.Create(TenantId.New(), AuthTestValues.RoleName("auditor"), "Read-only access"));

        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => context.SaveChangesAsync(CancellationToken.None));

        exception.Message.ShouldContain("Tenant guard violation");
    }

    [Fact]
    public async Task SaveChanges_Should_Succeed_WhenEntityBelongsToTheAmbientTenant()
    {
        Guid ambientTenant = Guid.NewGuid();
        await using AuthDbContext context = CreateContext(ambientTenant);
        context.Roles.Add(Role.Create(TenantId.From(ambientTenant), AuthTestValues.RoleName("auditor"), "Read-only access"));

        await context.SaveChangesAsync(CancellationToken.None);

        (await context.Roles.CountAsync(CancellationToken.None)).ShouldBe(1);
    }
}
