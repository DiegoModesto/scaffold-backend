using Auth.Domain.Permissions;
using Auth.Domain.Users;
using SharedKernel;

namespace Auth.Application.Abstractions.Identity;

public interface IPermissionResolver
{
    Task<Result<IReadOnlyCollection<PermissionCode>>> ResolveAsync(
        TenantId tenantId,
        UserId userId,
        CancellationToken cancellationToken);
}
