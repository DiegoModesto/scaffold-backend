using SharedKernel;

namespace Auth.Domain.Tenants;

/// <summary>Absolute http(s) URI the tenant is sent to after sign-in.</summary>
public sealed record RedirectUri : IValueObject<string>
{
    public const int MaxLength = 2000;

    private RedirectUri(string value) => Value = value;

    public string Value { get; }

    public static Result<RedirectUri> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result.Failure<RedirectUri>(TenantErrors.RedirectUriRequired);
        }

        string trimmed = input.Trim();

        if (trimmed.Length > MaxLength)
        {
            return Result.Failure<RedirectUri>(TenantErrors.RedirectUriTooLong);
        }

        // UriKind.Absolute alone is not enough: on Unix "/path" parses as file:///path.
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            return Result.Failure<RedirectUri>(TenantErrors.RedirectUriInvalid);
        }

        return new RedirectUri(trimmed);
    }

    public static explicit operator string(RedirectUri value) => value.Value;

    public override string ToString() => Value;
}
