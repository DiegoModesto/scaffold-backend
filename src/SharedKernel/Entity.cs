namespace SharedKernel;

public abstract class Entity
{
    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    public bool IsDeleted { get; private set; }

    protected void MarkCreated() => MarkCreated(DateTimeOffset.UtcNow);

    protected void MarkCreated(DateTimeOffset createdAt) => CreatedAt = createdAt;

    public void MarkDeleted()
    {
        IsDeleted = true;
        DeletedAt = DateTimeOffset.UtcNow;
    }
}
