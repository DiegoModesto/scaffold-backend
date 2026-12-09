using Auth.Application.Abstractions.Identity;
using Auth.Application.Users.GetEffectivePermissions;
using Auth.Domain.Permissions;
using Auth.Domain.Users;
using Moq;
using SharedKernel;
using Shouldly;

namespace Auth.Application.UnitTests.Users.GetEffectivePermissions;

public sealed class GetEffectivePermissionsQueryHandlerTests
{
    [Fact]
    public async Task Should_ReturnPermissions_WhenResolverSucceeds()
    {
        Guid tenantId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();
        IReadOnlyCollection<PermissionCode> codes =
            [AuthTestValues.PermissionCode("orders.read"), AuthTestValues.PermissionCode("orders.write")];

        var resolver = new Mock<IPermissionResolver>(MockBehavior.Strict);
        resolver
            .Setup(r => r.ResolveAsync(TenantId.From(tenantId), UserId.From(userId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(codes));

        var handler = new GetEffectivePermissionsQueryHandler(resolver.Object);

        var result = await handler.Handle(
            new GetEffectivePermissionsQuery(tenantId, userId),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(["orders.read", "orders.write"]);
        resolver.VerifyAll();
    }

    [Fact]
    public async Task Should_FailNotFound_WhenResolverFails()
    {
        Guid tenantId = Guid.NewGuid();
        Guid userId = Guid.NewGuid();

        var resolver = new Mock<IPermissionResolver>(MockBehavior.Strict);
        resolver
            .Setup(r => r.ResolveAsync(TenantId.From(tenantId), UserId.From(userId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<IReadOnlyCollection<PermissionCode>>(UserErrors.NotFound(UserId.From(userId))));

        var handler = new GetEffectivePermissionsQueryHandler(resolver.Object);

        var result = await handler.Handle(
            new GetEffectivePermissionsQuery(tenantId, userId),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("User.NotFound");
        resolver.VerifyAll();
    }
}
