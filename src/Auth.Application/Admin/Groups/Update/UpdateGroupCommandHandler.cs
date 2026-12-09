using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Groups;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Groups.Update;

public sealed class UpdateGroupCommandHandler(IAuthDbContext db, ITenantContext tenant)
    : ICommandHandler<UpdateGroupCommand>
{
    public async Task<Result> Handle(UpdateGroupCommand command, CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;
        var groupId = GroupId.From(command.Id);

        Result<GroupName> name = GroupName.Create(command.Name);
        if (name.IsFailure)
        {
            return Result.Failure(name.Error);
        }

        Group? group = await db.Groups.FirstOrDefaultAsync(
            g => g.Id == groupId && g.TenantId == tenantId && !g.IsDeleted,
            cancellationToken);

        if (group is null)
        {
            return Result.Failure(GroupErrors.NotFound(groupId));
        }

        if (group.Name != name.Value)
        {
            bool nameTaken = await db.Groups.AnyAsync(
                g => g.TenantId == tenantId && g.Name == name.Value && g.Id != groupId && !g.IsDeleted,
                cancellationToken);
            if (nameTaken)
            {
                return Result.Failure(GroupErrors.NameAlreadyTaken);
            }
        }

        group.UpdateDetails(
            name.Value,
            command.Description,
            command.EntraGroupId is { } entra ? EntraGroupId.From(entra) : null);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
