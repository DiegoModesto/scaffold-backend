using SharedKernel;

namespace Auth.Domain.Groups;

public readonly record struct GroupId(Guid Value)
    : IStronglyTypedId<GroupId, Guid>, IParsable<GroupId>
{
    public static GroupId New() => new(Guid.CreateVersion7());

    public static GroupId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();

    public static GroupId Parse(string s, IFormatProvider? provider) => new(Guid.Parse(s, provider));

    public static bool TryParse(string? s, IFormatProvider? provider, out GroupId result)
    {
        if (Guid.TryParse(s, provider, out Guid value))
        {
            result = new GroupId(value);
            return true;
        }

        result = default;
        return false;
    }
}
