using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Application.Admin.M2MClients.Dtos;
using Auth.Domain.M2MClients;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.M2MClients.GetM2MClient;

public sealed class GetM2MClientByIdQueryHandler(IAuthDbContext db, ITenantContext tenant)
    : IQueryHandler<GetM2MClientByIdQuery, M2MClientDetailResponse>
{
    public async Task<Result<M2MClientDetailResponse>> Handle(
        GetM2MClientByIdQuery query,
        CancellationToken cancellationToken)
    {
        TenantId tenantId = tenant.TenantId;
        var clientId = M2MClientId.From(query.Id);
        M2MClient? client = await db.M2MClients.FirstOrDefaultAsync(
            c => c.Id == clientId && c.TenantId == tenantId && !c.IsDeleted,
            cancellationToken);

        if (client is null)
        {
            return Result.Failure<M2MClientDetailResponse>(M2MClientErrors.NotFound(clientId));
        }

        return new M2MClientDetailResponse(
            client.Id.Value,
            client.ClientId.Value,
            client.DisplayName.Value,
            client.IsActive,
            [.. client.AllowedScopes]);
    }
}
