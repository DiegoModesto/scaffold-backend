using Auth.Domain.Common;
using Auth.Domain.Groups;
using Auth.Domain.M2MClients;
using Auth.Domain.Permissions;
using Auth.Domain.Roles;
using Auth.Domain.Tenants;
using SharedKernel;
using Shouldly;

namespace Auth.Domain.UnitTests.ValueObjects;

/// <summary>
/// Invariants of the Auth value objects. The validators mirror these rules for a good 400; these
/// tests pin the rules themselves, which hold even when a caller bypasses the validator.
/// </summary>
public sealed class ValueObjectRulesTests
{
    public static TheoryData<string, Func<string?, Result>, int> RequiredWithMaxLength => new()
    {
        { "Email", s => Email.Create(s), Email.MaxLength },
        { "DisplayName", s => DisplayName.Create(s), DisplayName.MaxLength },
        { "Role", s => RoleName.Create(s), RoleName.MaxLength },
        { "Group", s => GroupName.Create(s), GroupName.MaxLength },
        { "Permission", s => PermissionCode.Create(s), PermissionCode.MaxLength },
        { "M2MClient", s => ClientId.Create(s), ClientId.MaxLength },
        { "M2MClient", s => ClientSecretHash.Create(s), ClientSecretHash.MaxLength },
        { "Tenant", s => RedirectUri.Create(s), RedirectUri.MaxLength },
    };

    [Theory]
    [MemberData(nameof(RequiredWithMaxLength))]
    public void Create_Should_RejectBlank(string feature, Func<string?, Result> create, int maxLength)
    {
        _ = maxLength;

        foreach (string? blank in new[] { null, "", "   " })
        {
            Result result = create(blank);

            result.IsFailure.ShouldBeTrue();
            result.Error.Type.ShouldBe(ErrorType.Validation);
            result.Error.Code.ShouldStartWith(feature + ".");
        }
    }

    [Theory]
    [MemberData(nameof(RequiredWithMaxLength))]
    public void Create_Should_RejectOverMaxLength(string feature, Func<string?, Result> create, int maxLength)
    {
        // Starts with a valid shape so only the length rule can fail.
        string tooLong = "a@" + new string('b', maxLength);

        Result result = create(tooLong);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldStartWith(feature + ".");
        result.Error.Code.ShouldEndWith("TooLong");
    }

    [Theory]
    [InlineData("alice@acme.com")]
    [InlineData("  alice@acme.com  ")]
    public void Email_Should_AcceptAndTrim(string input)
    {
        Email.Create(input).Value.Value.ShouldBe("alice@acme.com");
    }

    [Fact]
    public void Email_Should_PreserveCase()
    {
        Email.Create("Alice@Acme.com").Value.Value.ShouldBe("Alice@Acme.com");
    }

    [Theory]
    [InlineData("no-at-sign")]
    [InlineData("@acme.com")]
    [InlineData("alice@")]
    [InlineData("a@b@c")]
    public void Email_Should_RejectMalformed(string input)
    {
        Email.Create(input).Error.ShouldBe(EmailErrors.Invalid);
    }

    [Fact]
    public void PermissionCode_Should_RejectWhitespace()
    {
        PermissionCode.Create("users read").Error.ShouldBe(PermissionErrors.CodeInvalid);
    }

    [Fact]
    public void PermissionCodes_Catalogue_Should_AllBeValid()
    {
        foreach ((string code, _) in PermissionCodes.All)
        {
            PermissionCode.Create(code).IsSuccess.ShouldBeTrue(code);
        }
    }

    [Theory]
    [InlineData("/relative/path")]
    [InlineData("not a uri")]
    [InlineData("ftp://acme.local/signin")]
    public void RedirectUri_Should_RequireAbsoluteUri(string input)
    {
        RedirectUri.Create(input).Error.ShouldBe(TenantErrors.RedirectUriInvalid);
    }

    [Fact]
    public void ValueObjects_Should_HaveStructuralEquality()
    {
        Email.Create("a@b.com").Value.ShouldBe(Email.Create("a@b.com").Value);
        RoleName.Create("admin").Value.ShouldNotBe(RoleName.Create("Admin").Value);
    }
}
