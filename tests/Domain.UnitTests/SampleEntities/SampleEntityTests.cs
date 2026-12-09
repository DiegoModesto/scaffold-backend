using Domain.SampleEntities;
using SharedKernel;
using Shouldly;

namespace Domain.UnitTests.SampleEntities;

public class SampleEntityTests
{
    private static SampleEntityName Name(string value) => SampleEntityName.Create(value).Value;

    [Fact]
    public void Create_Should_SetIdentityAndCreatedAt_AndNotBeDeleted()
    {
        var tenantId = TenantId.New();

        var entity = SampleEntity.Create(tenantId, Name("foo"), "bar");

        entity.Name.Value.ShouldBe("foo");
        entity.Description.ShouldBe("bar");
        entity.TenantId.ShouldBe(tenantId);
        entity.Id.Value.ShouldNotBe(Guid.Empty);
        entity.CreatedAt.ShouldNotBe(default);
        entity.IsDeleted.ShouldBeFalse();
        entity.DeletedAt.ShouldBeNull();
    }

    [Fact]
    public void MarkDeleted_Should_SoftDelete()
    {
        var entity = SampleEntity.Create(TenantId.New(), Name("foo"), null);

        entity.MarkDeleted();

        entity.IsDeleted.ShouldBeTrue();
        entity.DeletedAt.ShouldNotBeNull();
    }

    [Fact]
    public void Rename_Should_ReplaceName()
    {
        var entity = SampleEntity.Create(TenantId.New(), Name("foo"), null);

        entity.Rename(Name("bar"));

        entity.Name.Value.ShouldBe("bar");
    }
}
