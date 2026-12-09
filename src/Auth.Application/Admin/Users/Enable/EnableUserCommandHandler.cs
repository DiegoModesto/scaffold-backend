using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Users.Enable;

public sealed class EnableUserCommandHandler(IAuthDbContext db, ITenantContext tenant)
    : ICommandHandler<EnableUserCommand>
{
    public async Task<Result> Handle(EnableUserCommand command, CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;
        var userId = UserId.From(command.Id);
        User? user = await db.Users.FirstOrDefaultAsync(
            u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound(userId));
        }

        user.Enable();
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
