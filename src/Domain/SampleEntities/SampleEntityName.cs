using SharedKernel;

namespace Domain.SampleEntities;

public sealed record SampleEntityName : IValueObject<string>
{
    public const int MaxLength = 200;

    private SampleEntityName(string value) => Value = value;

    public string Value { get; }

    public static Result<SampleEntityName> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result.Failure<SampleEntityName>(SampleEntityErrors.NameRequired);
        }

        string trimmed = input.Trim();

        return trimmed.Length > MaxLength
            ? Result.Failure<SampleEntityName>(SampleEntityErrors.NameTooLong)
            : new SampleEntityName(trimmed);
    }

    public static explicit operator string(SampleEntityName name) => name.Value;

    public override string ToString() => Value;
}
