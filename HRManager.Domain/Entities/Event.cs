using System.ComponentModel.DataAnnotations;

namespace HRManager.Domain.Entities;

public class Event
{
    [Key]
    public long Id { get; set; }

    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public string? Notes { get; set; }
    public decimal Money { get; set; }
    public string? JustificationPath { get; set; }

    public long EventTypeId { get; set; }
    public EventType EventType { get; set; } = null!;

    public long EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
