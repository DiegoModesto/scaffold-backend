using SharedKernel;

namespace Domain.SampleEntities;

public readonly record struct SampleEntityId(Guid Value)
    : IStronglyTypedId<SampleEntityId, Guid>, IParsable<SampleEntityId>
{
    public static SampleEntityId New() => new(Guid.CreateVersion7());

    public static SampleEntityId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static SampleEntityId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out SampleEntityId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new SampleEntityId(value);
            return true;
        }

        result = default;
        return false;
    }
}
