using SharedKernel;

namespace Auth.Domain.Tenants;

/// <summary>Microsoft Entra directory id (<c>tid</c> claim). External identifier: never generated here.</summary>
public readonly record struct EntraTenantId(Guid Value)
    : IStronglyTypedId<EntraTenantId, Guid>, IParsable<EntraTenantId>
{
    public static EntraTenantId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static EntraTenantId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out EntraTenantId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new EntraTenantId(value);
            return true;
        }

        result = default;
        return false;
    }
}
