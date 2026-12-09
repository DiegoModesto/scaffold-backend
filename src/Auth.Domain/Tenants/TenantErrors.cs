using SharedKernel;

namespace Auth.Domain.Tenants;

public static class TenantErrors
{
    public static readonly Error Inactive = Error.Forbidden(
        "Tenant.Inactive",
        "The tenant is inactive and cannot be used.");

    public static readonly Error RedirectUriRequired = Error.Validation(
        "Tenant.RedirectUriRequired",
        "The default redirect URI is required.");

    public static readonly Error RedirectUriTooLong = Error.Validation(
        "Tenant.RedirectUriTooLong",
        $"The default redirect URI must be at most {RedirectUri.MaxLength} characters.");

    public static readonly Error RedirectUriInvalid = Error.Validation(
        "Tenant.RedirectUriInvalid",
        "The default redirect URI must be an absolute http(s) URI.");

    public static Error NotRegistered(EntraTenantId entraTenantId) => Error.NotFound(
        "Tenant.NotRegistered",
        $"The tenant with Entra tenant id '{entraTenantId}' is not registered.");
}
