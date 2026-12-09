using Auth.Domain.Tenants;
using Shouldly;

namespace Auth.Domain.UnitTests.Tenants;

public sealed class TenantTests
{
    [Fact]
    public void Create_ShouldInitializeActiveTenantWithEntraTenantId()
    {
        Guid entraTenantId = Guid.NewGuid();

        Tenant tenant = Tenant.Create(EntraTenantId.From(entraTenantId), AuthTestValues.DisplayName("Acme Corp"), AuthTestValues.RedirectUri("https://acme.local/signin-oidc"));

        tenant.Id.Value.ShouldNotBe(Guid.Empty);
        tenant.EntraTenantId.Value.ShouldBe(entraTenantId);
        tenant.DisplayName.Value.ShouldBe("Acme Corp");
        tenant.DefaultRedirectUri.Value.ShouldBe("https://acme.local/signin-oidc");
        tenant.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Deactivate_ShouldFlipIsActiveToFalse()
    {
        Tenant tenant = Tenant.Create(EntraTenantId.From(Guid.NewGuid()), AuthTestValues.DisplayName("Acme Corp"), AuthTestValues.RedirectUri("https://acme.local/signin-oidc"));

        tenant.Deactivate();

        tenant.IsActive.ShouldBeFalse();
    }
}
