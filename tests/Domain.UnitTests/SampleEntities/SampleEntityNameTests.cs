using Domain.SampleEntities;
using Shouldly;

namespace Domain.UnitTests.SampleEntities;

public class SampleEntityNameTests
{
    [Fact]
    public void Create_Should_TrimAndSucceed_WhenNameIsValid()
    {
        var result = SampleEntityName.Create("  Widget  ");

        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe("Widget");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_Fail_WhenNameIsBlank(string? input)
    {
        var result = SampleEntityName.Create(input);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("SampleEntity.NameRequired");
    }

    [Fact]
    public void Create_Should_Fail_WhenNameExceedsMaxLength()
    {
        var result = SampleEntityName.Create(new string('a', SampleEntityName.MaxLength + 1));

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("SampleEntity.NameTooLong");
    }

    [Fact]
    public void Equality_Should_BeStructural()
    {
        SampleEntityName a = SampleEntityName.Create("same").Value;
        SampleEntityName b = SampleEntityName.Create("same").Value;

        a.ShouldBe(b);
    }
}
