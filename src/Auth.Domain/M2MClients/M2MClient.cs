using Auth.Domain.Common;
using SharedKernel;

namespace Auth.Domain.M2MClients;

public sealed class M2MClient : Entity, ITenantOwned
{
    private readonly List<string> _allowedScopes = [];

    private M2MClient()
    {
    }

    public M2MClientId Id { get; private set; }

    public TenantId TenantId { get; private set; }

    public ClientId ClientId { get; private set; } = null!;

    public ClientSecretHash ClientSecretHash { get; private set; } = null!;

    public DisplayName DisplayName { get; private set; } = null!;

    public bool IsActive { get; private set; }

    // OAuth scope strings, persisted as a primitive collection. Allowlisted in
    // ArchitectureTests: a Scope value object would need an element converter on a
    // backing-field collection for no invariant beyond "non-empty".
    public IReadOnlyCollection<string> AllowedScopes => _allowedScopes;

    public static M2MClient Register(
        TenantId tenantId,
        ClientId clientId,
        ClientSecretHash clientSecretHash,
        DisplayName displayName,
        IEnumerable<string> allowedScopes)
    {
        var client = new M2MClient
        {
            Id = M2MClientId.New(),
            TenantId = tenantId,
            ClientId = clientId,
            ClientSecretHash = clientSecretHash,
            DisplayName = displayName,
            IsActive = true,
        };

        client._allowedScopes.AddRange(allowedScopes);
        client.MarkCreated();

        return client;
    }

    public void Deactivate() => IsActive = false;

    public void RotateSecret(ClientSecretHash newHash) => ClientSecretHash = newHash;
}
