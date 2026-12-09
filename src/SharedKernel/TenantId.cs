namespace SharedKernel;

/// <summary>
/// Tenant identifier. Lives in SharedKernel because both Domain and Auth.Domain need it and neither
/// may reference the other.
/// </summary>
public readonly record struct TenantId(Guid Value)
    : IStronglyTypedId<TenantId, Guid>, IParsable<TenantId>
{
    public static TenantId New() => new(Guid.CreateVersion7());

    public static TenantId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static TenantId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out TenantId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new TenantId(value);
            return true;
        }

        result = default;
        return false;
    }
}
