using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Domain.Common;
using Auth.Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Users.SyncEntra;

public sealed class SyncEntraUserCommandHandler(IAuthDbContext db)
    : ICommandHandler<SyncEntraUserCommand, Guid>
{
    public async Task<Result<Guid>> Handle(SyncEntraUserCommand command, CancellationToken cancellationToken)
    {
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

        var tenantId = TenantId.From(command.TenantId);
        var entraOid = EntraObjectId.From(command.EntraOid);

        User? byOid = await db.Users
            .FirstOrDefaultAsync(
                u => u.TenantId == tenantId && u.EntraOid == entraOid,
                cancellationToken);

        if (byOid is not null)
        {
            if (!byOid.IsActive)
            {
                return Result.Failure<Guid>(UserErrors.Disabled);
            }

            byOid.RecordLogin();
            await db.SaveChangesAsync(cancellationToken);
            return byOid.Id.Value;
        }

        User? byEmail = await db.Users
            .FirstOrDefaultAsync(
                u => u.TenantId == tenantId && u.Email == email.Value,
                cancellationToken);

        if (byEmail is not null)
        {
            if (!byEmail.IsPreProvisioned)
            {
                return Result.Failure<Guid>(UserErrors.Disabled);
            }

            byEmail.ActivateFromEntra(entraOid, displayName.Value);
            byEmail.RecordLogin();
            await db.SaveChangesAsync(cancellationToken);
            return byEmail.Id.Value;
        }

        var user = User.ProvisionFromEntra(tenantId, entraOid, email.Value, displayName.Value);
        user.RecordLogin();
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return user.Id.Value;
    }
}
