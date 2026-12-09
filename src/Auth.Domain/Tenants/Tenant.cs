using Auth.Domain.Common;
using SharedKernel;

namespace Auth.Domain.Tenants;

public sealed class Tenant : Entity
{
    private Tenant()
    {
    }

    public TenantId Id { get; private set; }

    public EntraTenantId EntraTenantId { get; private set; }

    public DisplayName DisplayName { get; private set; } = null!;

    public RedirectUri DefaultRedirectUri { get; private set; } = null!;

    public bool IsActive { get; private set; }

    public static Tenant Create(EntraTenantId entraTenantId, DisplayName displayName, RedirectUri defaultRedirectUri)
    {
        var tenant = new Tenant
        {
            Id = TenantId.New(),
            EntraTenantId = entraTenantId,
            DisplayName = displayName,
            DefaultRedirectUri = defaultRedirectUri,
            IsActive = true,
        };

        tenant.MarkCreated();

        return tenant;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
