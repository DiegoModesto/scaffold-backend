using SharedKernel;

namespace Auth.Domain.Groups;

public sealed record GroupName : IValueObject<string>
{
    public const int MaxLength = 200;

    private GroupName(string value) => Value = value;

    public string Value { get; }

    public static Result<GroupName> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result.Failure<GroupName>(GroupErrors.NameRequired);
        }

        string trimmed = input.Trim();

        if (trimmed.Length > MaxLength)
        {
            return Result.Failure<GroupName>(GroupErrors.NameTooLong);
        }

        return new GroupName(trimmed);
    }

    public static explicit operator string(GroupName value) => value.Value;

    public override string ToString() => Value;
}
