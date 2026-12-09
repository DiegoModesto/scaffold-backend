using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Roles.Update;

public sealed class UpdateRoleCommandHandler(IAuthDbContext db, ITenantContext tenant)
    : ICommandHandler<UpdateRoleCommand>
{
    public async Task<Result> Handle(UpdateRoleCommand command, CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;
        var roleId = RoleId.From(command.Id);

        Result<RoleName> name = RoleName.Create(command.Name);
        if (name.IsFailure)
        {
            return Result.Failure(name.Error);
        }

        Role? role = await db.Roles.FirstOrDefaultAsync(
            r => r.Id == roleId && r.TenantId == tenantId && !r.IsDeleted,
            cancellationToken);

        if (role is null)
        {
            return Result.Failure(RoleErrors.NotFound(roleId));
        }

        if (role.Name != name.Value)
        {
            bool taken = await db.Roles.AnyAsync(
                r => r.TenantId == tenantId && r.Name == name.Value && r.Id != roleId && !r.IsDeleted,
                cancellationToken);
            if (taken)
            {
                return Result.Failure(RoleErrors.NameAlreadyTaken);
            }
        }

        role.UpdateDetails(name.Value, command.Description);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
