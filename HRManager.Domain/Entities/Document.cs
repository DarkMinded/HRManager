using System.Diagnostics.CodeAnalysis;
namespace HRManager.Domain.Entities;

public class Document : Entity
{
    [ExcludeFromCodeCoverage]
    private Document()
    {
    }

    public Document(string fullPath, Guid createdById, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
            throw new ArgumentException("Document path is required.", nameof(fullPath));

        if (createdById == Guid.Empty)
            throw new ArgumentException("Creator identifier is required.", nameof(createdById));

        FullPath = fullPath.Trim();
        MarkCreated(createdAtUtc, createdById);
    }

    public string FullPath { get; private set; } = string.Empty;
    public string? Notes { get; private set; }

    public Guid? HREventId { get; private set; }
    public HREvent? HREvent { get; private set; }

    public void UpdateNotes(string? notes, Guid modifiedById, DateTime modifiedAtUtc)
    {
        if (modifiedById == Guid.Empty)
            throw new ArgumentException("Modifier identifier is required.", nameof(modifiedById));

        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        MarkUpdated(modifiedAtUtc, modifiedById);
    }

    public void AttachToEvent(HREvent? hrEvent)
    {
        HREvent = hrEvent;
        HREventId = hrEvent?.Id;
    }
}
