using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Application.Admin.Roles.Dtos;
using Auth.Domain.Permissions;
using Auth.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Roles.GetRole;

public sealed class GetRoleByIdQueryHandler(IAuthDbContext db, ITenantContext tenant)
    : IQueryHandler<GetRoleByIdQuery, RoleDetailResponse>
{
    public async Task<Result<RoleDetailResponse>> Handle(
        GetRoleByIdQuery query,
        CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;
        var roleId = RoleId.From(query.Id);
        Role? role = await db.Roles.FirstOrDefaultAsync(
            r => r.Id == roleId && r.TenantId == tenantId && !r.IsDeleted,
            cancellationToken);

        if (role is null)
        {
            return Result.Failure<RoleDetailResponse>(RoleErrors.NotFound(roleId));
        }

        PermissionId[] permissionIds = [.. role.PermissionIds];
        List<RolePermissionRef> permissions = await db.Permissions
            .Where(p => permissionIds.Contains(p.Id))
            .Select(p => new RolePermissionRef(p.Id.Value, p.Code.Value, p.Description))
            .ToListAsync(cancellationToken);

        return new RoleDetailResponse(role.Id.Value, role.Name.Value, role.Description, permissions);
    }
}
