namespace SharedKernel;

/// <summary>
/// Contract for a single-field identifier wrapper (<c>readonly record struct UserId(Guid Value)</c>).
/// <typeparamref name="TSelf"/> is the implementing struct, which lets converters build an id from
/// its underlying value. Ids are opaque: they carry no validation.
/// </summary>
public interface IStronglyTypedId<TSelf, TValue>
    where TSelf : struct, IStronglyTypedId<TSelf, TValue>
    where TValue : struct
{
    TValue Value { get; }

    static abstract TSelf From(TValue value);
}
