using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Application.NetSuite.Dtos;
using Auth.Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.NetSuite.InitiateSso;

public sealed class InitiateNetSuiteSsoCommandHandler(
    IAuthDbContext db,
    INetSuiteSamlSigner signer,
    ITenantContext tenantContext)
    : ICommandHandler<InitiateNetSuiteSsoCommand, SignedNetSuiteAssertion>
{
    public async Task<Result<SignedNetSuiteAssertion>> Handle(
        InitiateNetSuiteSsoCommand command,
        CancellationToken cancellationToken)
    {
        TenantId tenantId = tenantContext.TenantId;
        var userId = UserId.From(command.UserId);

        User? user = await db.Users
            .FirstOrDefaultAsync(
                u => u.Id == userId && u.TenantId == tenantId,
                cancellationToken);

        if (user is null)
        {
            return Result.Failure<SignedNetSuiteAssertion>(UserErrors.NotFound(userId));
        }

        if (!user.IsActive)
        {
            return Result.Failure<SignedNetSuiteAssertion>(UserErrors.Disabled);
        }

        if (user.NetSuiteEmail is null)
        {
            return Result.Failure<SignedNetSuiteAssertion>(UserErrors.NetSuiteEmailMissing);
        }

        SignedNetSuiteAssertion assertion = signer.Sign(
            user.NetSuiteEmail.Value,
            user.Id.Value,
            command.RelayState);

        return assertion;
    }
}
