using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Application.Admin.Users.Dtos;
using Auth.Domain.Groups;
using Auth.Domain.Roles;
using Auth.Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Users.GetUser;

public sealed class GetUserByIdQueryHandler(IAuthDbContext db, ITenantContext tenant)
    : IQueryHandler<GetUserByIdQuery, UserDetailResponse>
{
    public async Task<Result<UserDetailResponse>> Handle(
        GetUserByIdQuery query,
        CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;
        var userId = UserId.From(query.Id);

        User? user = await db.Users
            .FirstOrDefaultAsync(
                u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted,
                cancellationToken);

        if (user is null)
        {
            return Result.Failure<UserDetailResponse>(UserErrors.NotFound(userId));
        }

        // Look up role + group names so the UI doesn't have to round-trip per id.
        RoleId[] roleIds = [.. user.RoleIds];
        GroupId[] groupIds = [.. user.GroupIds];

        List<RoleRef> roles = await db.Roles
            .Where(r => roleIds.Contains(r.Id) && r.TenantId == tenantId && !r.IsDeleted)
            .Select(r => new RoleRef(r.Id.Value, r.Name.Value))
            .ToListAsync(cancellationToken);

        List<GroupRef> groups = await db.Groups
            .Where(g => groupIds.Contains(g.Id) && g.TenantId == tenantId && !g.IsDeleted)
            .Select(g => new GroupRef(g.Id.Value, g.Name.Value))
            .ToListAsync(cancellationToken);

        return new UserDetailResponse(
            user.Id.Value,
            user.Email.Value,
            user.DisplayName.Value,
            user.NetSuiteEmail?.Value,
            user.IsActive,
            user.IsPreProvisioned,
            user.EntraOid?.Value,
            user.LastLoginAt,
            roles,
            groups);
    }
}
