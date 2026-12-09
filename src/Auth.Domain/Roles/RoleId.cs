using SharedKernel;

namespace Auth.Domain.Roles;

public readonly record struct RoleId(Guid Value)
    : IStronglyTypedId<RoleId, Guid>, IParsable<RoleId>
{
    public static RoleId New() => new(Guid.CreateVersion7());

    public static RoleId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static RoleId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out RoleId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new RoleId(value);
            return true;
        }

        result = default;
        return false;
    }
}
