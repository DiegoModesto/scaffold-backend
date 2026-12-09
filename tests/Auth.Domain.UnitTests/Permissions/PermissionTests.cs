using Auth.Domain.Permissions;
using Shouldly;

namespace Auth.Domain.UnitTests.Permissions;

public sealed class PermissionTests
{
    [Fact]
    public void Create_ShouldStoreCodeAndDescription()
    {
        Permission permission = Permission.Create(AuthTestValues.PermissionCode("users.read"), "Read users");

        permission.Id.Value.ShouldNotBe(Guid.Empty);
        permission.Code.Value.ShouldBe("users.read");
        permission.Description.ShouldBe("Read users");
    }
}
