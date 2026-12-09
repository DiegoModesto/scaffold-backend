using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Application.Admin.Groups.Dtos;
using Auth.Domain.Groups;
using Auth.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Groups.GetGroup;

public sealed class GetGroupByIdQueryHandler(IAuthDbContext db, ITenantContext tenant)
    : IQueryHandler<GetGroupByIdQuery, GroupDetailResponse>
{
    public async Task<Result<GroupDetailResponse>> Handle(
        GetGroupByIdQuery query,
        CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;
        var groupId = GroupId.From(query.Id);
        Group? group = await db.Groups.FirstOrDefaultAsync(
            g => g.Id == groupId && g.TenantId == tenantId && !g.IsDeleted,
            cancellationToken);

        if (group is null)
        {
            return Result.Failure<GroupDetailResponse>(GroupErrors.NotFound(groupId));
        }

        RoleId[] roleIds = [.. group.RoleIds];
        List<GroupRoleRef> roles = await db.Roles
            .Where(r => roleIds.Contains(r.Id) && r.TenantId == tenantId && !r.IsDeleted)
            .Select(r => new GroupRoleRef(r.Id.Value, r.Name.Value))
            .ToListAsync(cancellationToken);

        return new GroupDetailResponse(
            group.Id.Value,
            group.Name.Value,
            group.Description,
            group.EntraGroupId?.Value,
            roles);
    }
}
