using SharedKernel;

namespace Auth.Domain.M2MClients;

public readonly record struct M2MClientId(Guid Value)
    : IStronglyTypedId<M2MClientId, Guid>, IParsable<M2MClientId>
{
    public static M2MClientId New() => new(Guid.CreateVersion7());

    public static M2MClientId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static M2MClientId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out M2MClientId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new M2MClientId(value);
            return true;
        }

        result = default;
        return false;
    }
}
