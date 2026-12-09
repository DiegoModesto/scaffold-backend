using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.SampleEntities.Dtos;
using Domain.SampleEntities;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Application.SampleEntities.GetById;

public sealed class GetSampleEntityByIdQueryHandler(
    IApplicationDbContext dbContext,
    IUserContext userContext)
    : IQueryHandler<GetSampleEntityByIdQuery, SampleEntityResponse>
{
    public async Task<Result<SampleEntityResponse>> Handle(
        GetSampleEntityByIdQuery query,
        CancellationToken cancellationToken)
    {
        var id = SampleEntityId.From(query.Id);
        TenantId? tenantId = userContext.TenantId is { } raw ? TenantId.From(raw) : null;

        // Typed ids compare whole inside the query; `.Value` is only read in the final projection.
        SampleEntityResponse? response = await dbContext.SampleEntities
            .Where(e => e.Id == id
                && !e.IsDeleted
                && (tenantId == null || e.TenantId == tenantId))
            .Select(e => new SampleEntityResponse(e.Id.Value, e.Name.Value, e.Description))
            .FirstOrDefaultAsync(cancellationToken);

        return response is null
            ? Result.Failure<SampleEntityResponse>(SampleEntityErrors.NotFound(id))
            : response;
    }
}
