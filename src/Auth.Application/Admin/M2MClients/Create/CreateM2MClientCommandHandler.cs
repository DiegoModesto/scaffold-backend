using Auth.Application.Abstractions.Crypto;
using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Application.Admin.M2MClients.Common;
using Auth.Application.Admin.M2MClients.Dtos;
using Auth.Domain.Common;
using Auth.Domain.M2MClients;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using SharedKernel;

namespace Auth.Application.Admin.M2MClients.Create;

public sealed class CreateM2MClientCommandHandler(
    IAuthDbContext db,
    ITenantContext tenant,
    IClientSecretHasher hasher,
    IOpenIddictApplicationManager openIddictApps)
    : ICommandHandler<CreateM2MClientCommand, CreateM2MClientResponse>
{
    public async Task<Result<CreateM2MClientResponse>> Handle(
        CreateM2MClientCommand command,
        CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;

        Result<ClientId> clientId = ClientId.Create(command.ClientId);
        if (clientId.IsFailure)
        {
            return Result.Failure<CreateM2MClientResponse>(clientId.Error);
        }

        Result<DisplayName> displayName = DisplayName.Create(command.DisplayName);
        if (displayName.IsFailure)
        {
            return Result.Failure<CreateM2MClientResponse>(displayName.Error);
        }

        bool exists = await db.M2MClients.AnyAsync(
            c => c.ClientId == clientId.Value && !c.IsDeleted,
            cancellationToken);

        if (exists)
        {
            return Result.Failure<CreateM2MClientResponse>(M2MClientErrors.ClientIdAlreadyTaken);
        }

        string plaintextSecret = SecretGenerator.Generate();
        var client = M2MClient.Register(
            tenantId,
            clientId.Value,
            hasher.Hash(plaintextSecret),
            displayName.Value,
            command.AllowedScopes);

        db.M2MClients.Add(client);
        await db.SaveChangesAsync(cancellationToken);

        // Mirror the domain entity into OpenIddict so the client can use the token endpoint.
        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = clientId.Value.Value,
            ClientSecret = plaintextSecret,
            ClientType = OpenIddictConstants.ClientTypes.Confidential,
            DisplayName = displayName.Value.Value,
            Permissions =
            {
                OpenIddictConstants.Permissions.Endpoints.Token,
                OpenIddictConstants.Permissions.GrantTypes.ClientCredentials,
            },
        };

        foreach (string scope in command.AllowedScopes)
        {
            descriptor.Permissions.Add(OpenIddictConstants.Permissions.Prefixes.Scope + scope);
        }

        await openIddictApps.CreateAsync(descriptor, cancellationToken);

        return new CreateM2MClientResponse(client.Id.Value, client.ClientId.Value, plaintextSecret);
    }
}
