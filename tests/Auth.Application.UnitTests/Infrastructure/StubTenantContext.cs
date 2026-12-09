using Auth.Application.Abstractions.Tenancy;
using SharedKernel;

namespace Auth.Application.UnitTests.Infrastructure;

public sealed class StubTenantContext(Guid tenantId) : ITenantContext
{
    public TenantId TenantId { get; } = TenantId.From(tenantId);

    public bool HasTenant => true;
}
