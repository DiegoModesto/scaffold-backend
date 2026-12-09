using SharedKernel;

namespace Auth.Domain.Permissions;

/// <summary>Permission code such as <c>users.read</c>. Travels as the <c>permission</c> claim.</summary>
public sealed record PermissionCode : IValueObject<string>
{
    public const int MaxLength = 100;

    private PermissionCode(string value) => Value = value;

    public string Value { get; }

    public static Result<PermissionCode> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result.Failure<PermissionCode>(PermissionErrors.CodeRequired);
        }

        string trimmed = input.Trim();

        if (trimmed.Length > MaxLength)
        {
            return Result.Failure<PermissionCode>(PermissionErrors.CodeTooLong);
        }

        if (trimmed.Any(char.IsWhiteSpace))
        {
            return Result.Failure<PermissionCode>(PermissionErrors.CodeInvalid);
        }

        return new PermissionCode(trimmed);
    }

    public static explicit operator string(PermissionCode value) => value.Value;

    public override string ToString() => Value;
}
