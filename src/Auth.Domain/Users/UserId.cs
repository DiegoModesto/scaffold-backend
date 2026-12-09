using SharedKernel;

namespace Auth.Domain.Users;

public readonly record struct UserId(Guid Value)
    : IStronglyTypedId<UserId, Guid>, IParsable<UserId>
{
    public static UserId New() => new(Guid.CreateVersion7());

    public static UserId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static UserId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out UserId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new UserId(value);
            return true;
        }

        result = default;
        return false;
    }
}
