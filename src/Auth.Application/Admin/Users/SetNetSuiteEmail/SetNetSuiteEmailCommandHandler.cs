using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Common;
using Auth.Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Users.SetNetSuiteEmail;

public sealed class SetNetSuiteEmailCommandHandler(IAuthDbContext db, ITenantContext tenant)
    : ICommandHandler<SetNetSuiteEmailCommand>
{
    public async Task<Result> Handle(SetNetSuiteEmailCommand command, CancellationToken cancellationToken)
    {
        // null / blank clears the NetSuite e-mail; anything else must be a valid address.
        Email? netSuiteEmail = null;
        if (!string.IsNullOrWhiteSpace(command.NetSuiteEmail))
        {
            Result<Email> parsed = Email.Create(command.NetSuiteEmail);
            if (parsed.IsFailure)
            {
                return Result.Failure(parsed.Error);
            }

            netSuiteEmail = parsed.Value;
        }

        TenantId tenantId = tenant.TenantId;
        var userId = UserId.From(command.Id);
        User? user = await db.Users.FirstOrDefaultAsync(
            u => u.Id == userId && u.TenantId == tenantId && !u.IsDeleted,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(UserErrors.NotFound(userId));
        }

        user.SetNetSuiteEmail(netSuiteEmail);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
