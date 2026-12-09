using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Roles.Create;

public sealed class CreateRoleCommandHandler(IAuthDbContext db, ITenantContext tenant)
    : ICommandHandler<CreateRoleCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateRoleCommand command, CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;

        Result<RoleName> name = RoleName.Create(command.Name);
        if (name.IsFailure)
        {
            return Result.Failure<Guid>(name.Error);
        }

        bool exists = await db.Roles.AnyAsync(
            r => r.TenantId == tenantId && r.Name == name.Value && !r.IsDeleted,
            cancellationToken);

        if (exists)
        {
            return Result.Failure<Guid>(RoleErrors.NameAlreadyTaken);
        }

        var role = Role.Create(tenantId, name.Value, command.Description);
        db.Roles.Add(role);
        await db.SaveChangesAsync(cancellationToken);
        return role.Id.Value;
    }
}
