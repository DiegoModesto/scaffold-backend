using Auth.Domain.Groups;
using SharedKernel;
using Shouldly;

namespace Auth.Domain.UnitTests.Groups;

public sealed class GroupTests
{
    [Fact]
    public void LinkEntraGroup_StoresEntraGroupId()
    {
        Group group = Group.Create(TenantId.New(), AuthTestValues.GroupName("Engineers"), "Engineering team");
        Guid entraGroupId = Guid.NewGuid();

        group.LinkEntraGroup(EntraGroupId.From(entraGroupId));

        group.EntraGroupId?.Value.ShouldBe(entraGroupId);
    }

    [Fact]
    public void UpdateDetails_UpdatesAllFields()
    {
        Group group = Group.Create(TenantId.New(), AuthTestValues.GroupName("Old"), "Old desc");
        Guid newEntra = Guid.NewGuid();

        group.UpdateDetails(AuthTestValues.GroupName("New"), "New desc", EntraGroupId.From(newEntra));

        group.Name.Value.ShouldBe("New");
        group.Description.ShouldBe("New desc");
        group.EntraGroupId?.Value.ShouldBe(newEntra);
    }

    [Fact]
    public void Delete_SetsIsDeletedAndDeletedAt()
    {
        Group group = Group.Create(TenantId.New(), AuthTestValues.GroupName("Eng"), "Eng team");

        group.MarkDeleted();

        group.IsDeleted.ShouldBeTrue();
        group.DeletedAt.ShouldNotBeNull();
    }
}
