using SharedKernel;

namespace Domain.SampleEntities;

public sealed class SampleEntity : Entity, ITenantOwned
{
    public const int DescriptionMaxLength = 2000;

    private SampleEntity()
    {
    }

    public SampleEntityId Id { get; private set; }

    public TenantId TenantId { get; private set; }

    public SampleEntityName Name { get; private set; } = null!;

    // Free text whose only rule is a max length: a value object would buy no invariant.
    public string? Description { get; private set; }

    public static SampleEntity Create(TenantId tenantId, SampleEntityName name, string? description)
    {
        var entity = new SampleEntity
        {
            Id = SampleEntityId.New(),
            TenantId = tenantId,
            Name = name,
            Description = description,
        };

        entity.MarkCreated();

        return entity;
    }

    public void Rename(SampleEntityName name) => Name = name;
}
