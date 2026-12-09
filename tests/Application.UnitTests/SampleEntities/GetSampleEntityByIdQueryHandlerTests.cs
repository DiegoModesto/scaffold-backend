using Application.Abstractions.Authentication;
using Application.SampleEntities.GetById;
using Domain.SampleEntities;
using Infra.Database;
using Microsoft.EntityFrameworkCore;
using Moq;
using SharedKernel;
using Shouldly;

namespace Application.UnitTests.SampleEntities;

public class GetSampleEntityByIdQueryHandlerTests
{
    // The production context over EF InMemory, so the test exercises the real mapping
    // (value-object converters included) rather than a hand-rolled model.
    private static ApplicationDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"sample-{Guid.NewGuid()}")
            .Options);

    private static SampleEntity NewEntity(Guid tenantId, string? description = null) =>
        SampleEntity.Create(TenantId.From(tenantId), SampleEntityName.Create("Test").Value, description);

    private static IUserContext CreateUserContext(Guid? tenantId)
    {
        var mock = new Mock<IUserContext>();
        mock.SetupGet(u => u.TenantId).Returns(tenantId);
        return mock.Object;
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenEntityDoesNotExist()
    {
        await using var ctx = CreateContext();
        var handler = new GetSampleEntityByIdQueryHandler(ctx, CreateUserContext(Guid.NewGuid()));

        var result = await handler.Handle(
            new GetSampleEntityByIdQuery(Guid.NewGuid()),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("SampleEntity.NotFound");
    }

    [Fact]
    public async Task Handle_Should_ReturnEntity_WhenFound()
    {
        Guid tenantId = Guid.NewGuid();
        await using var ctx = CreateContext();
        SampleEntity entity = NewEntity(tenantId, "d");
        ctx.SampleEntities.Add(entity);
        await ctx.SaveChangesAsync();

        var handler = new GetSampleEntityByIdQueryHandler(ctx, CreateUserContext(tenantId));
        var result = await handler.Handle(new GetSampleEntityByIdQuery(entity.Id.Value), CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(entity.Id.Value);
        result.Value.Name.ShouldBe("Test");
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenEntityIsSoftDeleted()
    {
        Guid tenantId = Guid.NewGuid();
        await using var ctx = CreateContext();
        SampleEntity entity = NewEntity(tenantId);
        entity.MarkDeleted();
        ctx.SampleEntities.Add(entity);
        await ctx.SaveChangesAsync();

        var handler = new GetSampleEntityByIdQueryHandler(ctx, CreateUserContext(tenantId));
        var result = await handler.Handle(new GetSampleEntityByIdQuery(entity.Id.Value), CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenEntityBelongsToAnotherTenant()
    {
        await using var ctx = CreateContext();
        SampleEntity entity = NewEntity(Guid.NewGuid());
        ctx.SampleEntities.Add(entity);
        await ctx.SaveChangesAsync();

        var handler = new GetSampleEntityByIdQueryHandler(ctx, CreateUserContext(Guid.NewGuid()));
        var result = await handler.Handle(new GetSampleEntityByIdQuery(entity.Id.Value), CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
    }
}
