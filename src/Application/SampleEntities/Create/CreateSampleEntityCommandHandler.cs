using Application.Abstractions.Authentication;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.SampleEntities;
using SharedKernel;

namespace Application.SampleEntities.Create;

public sealed class CreateSampleEntityCommandHandler(
    IApplicationDbContext dbContext,
    IUserContext userContext)
    : ICommandHandler<CreateSampleEntityCommand, Guid>
{
    public async Task<Result<Guid>> Handle(
        CreateSampleEntityCommand command,
        CancellationToken cancellationToken)
    {
        Guid tenantId = userContext.TenantId
            ?? throw new InvalidOperationException("TenantId is required to create a SampleEntity.");

        // The validator already produced an aggregated 400 for bad input; the value object still
        // guards the invariant for callers that bypass it (jobs, seeders, other entrypoints).
        Result<SampleEntityName> name = SampleEntityName.Create(command.Name);
        if (name.IsFailure)
        {
            return Result.Failure<Guid>(name.Error);
        }

        var entity = SampleEntity.Create(TenantId.From(tenantId), name.Value, command.Description);

        dbContext.SampleEntities.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return entity.Id.Value;
    }
}
