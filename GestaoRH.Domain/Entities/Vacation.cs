using System.ComponentModel.DataAnnotations;

namespace GestaoRH.Domain.Entities;

public class Vacation
{
    [Key]
    public int Id { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public required string Status { get; set; }

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
