using SharedKernel;

namespace Auth.Domain.Roles;

public sealed record RoleName : IValueObject<string>
{
    public const int MaxLength = 200;

    private RoleName(string value) => Value = value;

    public string Value { get; }

    public static Result<RoleName> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result.Failure<RoleName>(RoleErrors.NameRequired);
        }

        string trimmed = input.Trim();

        if (trimmed.Length > MaxLength)
        {
            return Result.Failure<RoleName>(RoleErrors.NameTooLong);
        }

        return new RoleName(trimmed);
    }

    public static explicit operator string(RoleName value) => value.Value;

    public override string ToString() => Value;
}
