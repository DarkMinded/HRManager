using System.ComponentModel.DataAnnotations;

namespace HRManager.Domain.Entities;

public class HREvent
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public string? Notes { get; set; }
    public decimal Money { get; set; }
    public IEnumerable<Document> Documents { get; set; }

    public Guid EventTypeId { get; set; }
    public HREventType EventType { get; set; } = null!;

    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
