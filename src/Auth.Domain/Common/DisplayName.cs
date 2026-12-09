using SharedKernel;

namespace Auth.Domain.Common;

/// <summary>Human-readable name shown in the admin UI.</summary>
public sealed record DisplayName : IValueObject<string>
{
    public const int MaxLength = 200;

    private DisplayName(string value) => Value = value;

    public string Value { get; }

    public static Result<DisplayName> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result.Failure<DisplayName>(DisplayNameErrors.Required);
        }

        string trimmed = input.Trim();

        if (trimmed.Length > MaxLength)
        {
            return Result.Failure<DisplayName>(DisplayNameErrors.TooLong);
        }

        return new DisplayName(trimmed);
    }

    public static explicit operator string(DisplayName value) => value.Value;

    public override string ToString() => Value;
}
