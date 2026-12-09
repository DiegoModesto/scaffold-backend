using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Groups;
using Auth.Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Users.AddToGroup;

public sealed class AddUserToGroupCommandHandler(IAuthDbContext db, ITenantContext tenant)
    : ICommandHandler<AddUserToGroupCommand>
{
    public async Task<Result> Handle(AddUserToGroupCommand command, CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;
        var userId = UserId.From(command.UserId);
        var groupId = GroupId.From(command.GroupId);

        User? user = await db.Users.FirstOrDefaultAsync(
            u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound(userId));
        }

        bool groupExists = await db.Groups.AnyAsync(
            g => g.Id == groupId && g.TenantId == tenantId && !g.IsDeleted,
            cancellationToken);

        if (!groupExists)
        {
            return Result.Failure(GroupErrors.NotFound(groupId));
        }

        user.AddToGroup(groupId);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
