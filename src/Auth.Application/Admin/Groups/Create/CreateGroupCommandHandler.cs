using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Groups;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Groups.Create;

public sealed class CreateGroupCommandHandler(IAuthDbContext db, ITenantContext tenant)
    : ICommandHandler<CreateGroupCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateGroupCommand command, CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;

        Result<GroupName> name = GroupName.Create(command.Name);
        if (name.IsFailure)
        {
            return Result.Failure<Guid>(name.Error);
        }

        bool exists = await db.Groups.AnyAsync(
            g => g.TenantId == tenantId && g.Name == name.Value && !g.IsDeleted,
            cancellationToken);

        if (exists)
        {
            return Result.Failure<Guid>(GroupErrors.NameAlreadyTaken);
        }

        var group = Group.Create(tenantId, name.Value, command.Description);
        if (command.EntraGroupId is { } entra)
        {
            group.LinkEntraGroup(EntraGroupId.From(entra));
        }

        db.Groups.Add(group);
        await db.SaveChangesAsync(cancellationToken);
        return group.Id.Value;
    }
}
