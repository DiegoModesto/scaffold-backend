using SharedKernel;

namespace Auth.Domain.Groups;

/// <summary>Microsoft Entra object id of a security group. External identifier: never generated here.</summary>
public readonly record struct EntraGroupId(Guid Value)
    : IStronglyTypedId<EntraGroupId, Guid>, IParsable<EntraGroupId>
{
    public static EntraGroupId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static EntraGroupId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out EntraGroupId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new EntraGroupId(value);
            return true;
        }

        result = default;
        return false;
    }
}
