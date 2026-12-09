using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Domain.Common;
using Auth.Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Users.PreProvision;

public sealed class PreProvisionUserCommandHandler(IAuthDbContext db, ITenantContext tenant)
    : ICommandHandler<PreProvisionUserCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        PreProvisionUserCommand command,
        CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;

        Result<Email> email = Email.Create(command.Email);
        if (email.IsFailure)
        {
            return Result.Failure<Guid>(email.Error);
        }

        Result<DisplayName> displayName = DisplayName.Create(command.DisplayName);
        if (displayName.IsFailure)
        {
            return Result.Failure<Guid>(displayName.Error);
        }

        Email? netSuiteEmail = null;
        if (!string.IsNullOrWhiteSpace(command.NetSuiteEmail))
        {
            Result<Email> parsed = Email.Create(command.NetSuiteEmail);
            if (parsed.IsFailure)
            {
                return Result.Failure<Guid>(parsed.Error);
            }

            netSuiteEmail = parsed.Value;
        }

        bool exists = await db.Users.AnyAsync(
            u => u.TenantId == tenantId && u.Email == email.Value && !u.IsDeleted,
            cancellationToken);

        if (exists)
        {
            return Result.Failure<Guid>(UserErrors.EmailAlreadyTaken);
        }

        var user = User.PreProvision(tenantId, email.Value, displayName.Value);
        if (netSuiteEmail is not null)
        {
            user.SetNetSuiteEmail(netSuiteEmail);
        }

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return user.Id.Value;
    }
}
