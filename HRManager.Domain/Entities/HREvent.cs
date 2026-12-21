using System.Diagnostics.CodeAnalysis;
namespace HRManager.Domain.Entities;

public class HREvent : Entity
{
    [ExcludeFromCodeCoverage]
    private HREvent()
    {
    }

    public HREvent(
        Guid employeeId,
        Guid eventTypeId,
        DateTime startDateTime,
        DateTime endDateTime,
        decimal money,
        string? notes = null)
    {
        if (employeeId == Guid.Empty)
            throw new ArgumentException("Employee identifier is required.", nameof(employeeId));

        if (eventTypeId == Guid.Empty)
            throw new ArgumentException("Event type identifier is required.", nameof(eventTypeId));

        if (endDateTime <= startDateTime)
            throw new ArgumentException("Event end must be after start.", nameof(endDateTime));

        ChangeMoney(money);
        EmployeeId = employeeId;
        EventTypeId = eventTypeId;
        StartDateTime = NormalizeUtc(startDateTime);
        EndDateTime = NormalizeUtc(endDateTime);
        UpdateNotes(notes);
    }

    public DateTime StartDateTime { get; private set; }
    public DateTime EndDateTime { get; private set; }
    public string? Notes { get; private set; }
    public decimal Money { get; private set; }

    public ICollection<Document> Documents { get; private set; } = [];

    public Guid EventTypeId { get; private set; }
    public HREventType EventType { get; private set; } = null!;

    public Guid EmployeeId { get; private set; }
    public Employee Employee { get; private set; } = null!;

    public void ChangeMoney(decimal money)
    {
        if (money < 0)
            throw new ArgumentOutOfRangeException(nameof(money), "Event money cannot be negative.");

        Money = money;
    }

    public void UpdateNotes(string? notes)
    {
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void AddDocument(Document document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Documents.Add(document);
        document.AttachToEvent(this);
    }
}
