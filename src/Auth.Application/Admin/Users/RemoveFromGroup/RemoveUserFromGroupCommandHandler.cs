using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Groups;
using Auth.Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Users.RemoveFromGroup;

public sealed class RemoveUserFromGroupCommandHandler(IAuthDbContext db, ITenantContext tenant)
    : ICommandHandler<RemoveUserFromGroupCommand>
{
    public async Task<Result> Handle(RemoveUserFromGroupCommand command, CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;
        var userId = UserId.From(command.UserId);
        User? user = await db.Users.FirstOrDefaultAsync(
            u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound(userId));
        }

        user.RemoveFromGroup(GroupId.From(command.GroupId));
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
