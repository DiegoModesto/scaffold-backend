using Auth.Application.Abstractions.Identity;
using Auth.Application.Abstractions.Messaging;
using Auth.Domain.Permissions;
using Auth.Domain.Users;
using SharedKernel;

namespace Auth.Application.Users.GetEffectivePermissions;

public sealed class GetEffectivePermissionsQueryHandler(IPermissionResolver resolver)
    : IQueryHandler<GetEffectivePermissionsQuery, IReadOnlyCollection<string>>
{
    public async Task<Result<IReadOnlyCollection<string>>> Handle(
        GetEffectivePermissionsQuery query,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyCollection<PermissionCode>> codes = await resolver.ResolveAsync(
            TenantId.From(query.TenantId),
            UserId.From(query.UserId),
            cancellationToken);

        return codes.IsSuccess
            ? Result.Success<IReadOnlyCollection<string>>([.. codes.Value.Select(c => c.Value)])
            : Result.Failure<IReadOnlyCollection<string>>(codes.Error);
    }
}
