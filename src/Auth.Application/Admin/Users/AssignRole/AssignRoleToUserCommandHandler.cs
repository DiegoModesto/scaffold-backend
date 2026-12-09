using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Roles;
using Auth.Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Users.AssignRole;

public sealed class AssignRoleToUserCommandHandler(IAuthDbContext db, ITenantContext tenant)
    : ICommandHandler<AssignRoleToUserCommand>
{
    public async Task<Result> Handle(AssignRoleToUserCommand command, CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;
        var userId = UserId.From(command.UserId);
        var roleId = RoleId.From(command.RoleId);

        User? user = await db.Users.FirstOrDefaultAsync(
            u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound(userId));
        }

        bool roleExists = await db.Roles.AnyAsync(
            r => r.Id == roleId && r.TenantId == tenantId && !r.IsDeleted,
            cancellationToken);

        if (!roleExists)
        {
            return Result.Failure(RoleErrors.NotFound(roleId));
        }

        user.AssignRole(roleId);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
