using SharedKernel;

namespace Auth.Domain.Users;

/// <summary>Microsoft Entra object id (<c>oid</c> claim) of a user. External identifier: never generated here.</summary>
public readonly record struct EntraObjectId(Guid Value)
    : IStronglyTypedId<EntraObjectId, Guid>, IParsable<EntraObjectId>
{
    public static EntraObjectId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static EntraObjectId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out EntraObjectId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new EntraObjectId(value);
            return true;
        }

        result = default;
        return false;
    }
}
