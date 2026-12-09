namespace SharedKernel;

/// <summary>
/// Marker for a single-field business value object (<c>sealed record Email</c>). The implementing
/// record keeps its constructor private and exposes a static <c>Create</c> returning
/// <see cref="Result{TValue}"/>, so an invalid instance cannot exist.
/// Persistence rehydrates through the private constructor (see <c>Infra.Database.Conventions</c>),
/// so tightening a rule later never makes existing rows unreadable.
/// </summary>
public interface IValueObject<out TValue>
    where TValue : notnull
{
    TValue Value { get; }
}
