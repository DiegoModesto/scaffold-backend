using SharedKernel;

namespace Auth.Domain.Common;

/// <summary>E-mail address. Trimmed, case preserved (uniqueness is per tenant and case-sensitive, as before).</summary>
public sealed record Email : IValueObject<string>
{
    public const int MaxLength = 320;

    private Email(string value) => Value = value;

    public string Value { get; }

    public static Result<Email> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result.Failure<Email>(EmailErrors.Required);
        }

        string trimmed = input.Trim();

        if (trimmed.Length > MaxLength)
        {
            return Result.Failure<Email>(EmailErrors.TooLong);
        }

        if (!IsWellFormed(trimmed))
        {
            return Result.Failure<Email>(EmailErrors.Invalid);
        }

        return new Email(trimmed);
    }

    public static explicit operator string(Email value) => value.Value;

    public override string ToString() => Value;

    // Same shape check as FluentValidation's EmailAddress(): exactly one '@', not first or last.
    private static bool IsWellFormed(string value)
    {
        int at = value.IndexOf('@', StringComparison.Ordinal);
        return at > 0 && at < value.Length - 1 && at == value.LastIndexOf('@');
    }
}
