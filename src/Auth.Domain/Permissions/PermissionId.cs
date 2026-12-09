using SharedKernel;

namespace Auth.Domain.Permissions;

public readonly record struct PermissionId(Guid Value)
    : IStronglyTypedId<PermissionId, Guid>, IParsable<PermissionId>
{
    public static PermissionId New() => new(Guid.CreateVersion7());

    public static PermissionId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static PermissionId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out PermissionId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new PermissionId(value);
            return true;
        }

        result = default;
        return false;
    }
}
