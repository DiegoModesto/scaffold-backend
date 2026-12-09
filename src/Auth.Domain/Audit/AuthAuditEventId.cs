using SharedKernel;

namespace Auth.Domain.Audit;

public readonly record struct AuthAuditEventId(Guid Value)
    : IStronglyTypedId<AuthAuditEventId, Guid>, IParsable<AuthAuditEventId>
{
    public static AuthAuditEventId New() => new(Guid.CreateVersion7());

    public static AuthAuditEventId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static AuthAuditEventId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out AuthAuditEventId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new AuthAuditEventId(value);
            return true;
        }

        result = default;
        return false;
    }
}
