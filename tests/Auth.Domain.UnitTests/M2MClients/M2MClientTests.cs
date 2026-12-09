using Auth.Domain.M2MClients;
using SharedKernel;
using Shouldly;

namespace Auth.Domain.UnitTests.M2MClients;

public sealed class M2MClientTests
{
    [Fact]
    public void Register_ShouldCreateActiveClient()
    {
        Guid tenantId = Guid.NewGuid();
        string[] scopes = ["users.read", "users.write"];

        M2MClient client = M2MClient.Register(TenantId.From(tenantId), AuthTestValues.ClientId("client-1"), AuthTestValues.SecretHash("hash"), AuthTestValues.DisplayName("Client One"), scopes);

        client.Id.Value.ShouldNotBe(Guid.Empty);
        client.TenantId.Value.ShouldBe(tenantId);
        client.ClientId.Value.ShouldBe("client-1");
        client.ClientSecretHash.Value.ShouldBe("hash");
        client.DisplayName.Value.ShouldBe("Client One");
        client.IsActive.ShouldBeTrue();
        client.AllowedScopes.Count.ShouldBe(2);
        client.AllowedScopes.ShouldContain("users.read");
        client.AllowedScopes.ShouldContain("users.write");
    }

    [Fact]
    public void Deactivate_FlipsIsActive()
    {
        M2MClient client = M2MClient.Register(TenantId.New(), AuthTestValues.ClientId("c"), AuthTestValues.SecretHash("h"), AuthTestValues.DisplayName("n"), []);

        client.Deactivate();

        client.IsActive.ShouldBeFalse();
    }
}
