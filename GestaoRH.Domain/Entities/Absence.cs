using System.ComponentModel.DataAnnotations;

namespace GestaoRH.Domain.Entities;

public class Absence
{
    [Key]
    public int Id { get; set; }

    public required string AbsenceType { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string? Justification { get; set; }

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
