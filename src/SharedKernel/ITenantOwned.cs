namespace SharedKernel;

/// <summary>
/// Implemented by every aggregate that belongs to exactly one tenant. The tenant guard in the
/// DbContexts relies on this contract instead of a string lookup on a "TenantId" column.
/// </summary>
public interface ITenantOwned
{
    TenantId TenantId { get; }
}
