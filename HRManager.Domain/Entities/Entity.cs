namespace HRManager.Domain.Entities;

public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public bool IsDeleted { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Guid? CreatedById { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public Guid? UpdatedById { get; private set; }

    public void MarkCreated(DateTime utcNow, Guid? userId = null)
    {
        EnsureUtc(utcNow);
        CreatedAtUtc = utcNow;
        CreatedById = userId;
    }

    public void MarkUpdated(DateTime utcNow, Guid? userId = null)
    {
        EnsureUtc(utcNow);
        UpdatedAtUtc = utcNow;
        UpdatedById = userId;
    }

    public void SoftDelete(DateTime utcNow, Guid? userId = null)
    {
        MarkUpdated(utcNow, userId);
        IsDeleted = true;
    }

    public void Restore(DateTime utcNow, Guid? userId = null)
    {
        MarkUpdated(utcNow, userId);
        IsDeleted = false;
    }

    protected static DateTime NormalizeUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static void EnsureUtc(DateTime utcNow)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
            throw new ArgumentException("Timestamp must be in UTC.", nameof(utcNow));
    }
}
