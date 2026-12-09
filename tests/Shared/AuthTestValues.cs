using Auth.Domain.Common;
using Auth.Domain.Groups;
using Auth.Domain.M2MClients;
using Auth.Domain.Permissions;
using Auth.Domain.Roles;
using Auth.Domain.Tenants;

namespace Auth.TestSupport;

/// <summary>
/// Builds valid Auth.Domain value objects for test arrangement. Throws (via Result.Value) when a
/// test passes an invalid literal — that is a broken test, not a case to handle.
/// Linked into every Auth test project (see their .csproj).
/// </summary>
internal static class AuthTestValues
{
    public static Email Email(string value) => Auth.Domain.Common.Email.Create(value).Value;

    public static DisplayName DisplayName(string value) => Auth.Domain.Common.DisplayName.Create(value).Value;

    public static RoleName RoleName(string value) => Auth.Domain.Roles.RoleName.Create(value).Value;

    public static GroupName GroupName(string value) => Auth.Domain.Groups.GroupName.Create(value).Value;

    public static PermissionCode PermissionCode(string value) => Auth.Domain.Permissions.PermissionCode.Create(value).Value;

    public static ClientId ClientId(string value) => Auth.Domain.M2MClients.ClientId.Create(value).Value;

    public static ClientSecretHash SecretHash(string value) => ClientSecretHash.Create(value).Value;

    public static RedirectUri RedirectUri(string value) => Auth.Domain.Tenants.RedirectUri.Create(value).Value;
}
