using System.ComponentModel.DataAnnotations;

namespace GestaoRH.Domain.Entities;

public class Contract
{
    [Key]
    public int Id { get; set; }

    public required string ContractType { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? SpecialConditions { get; set; }
    public bool IsRenewable { get; set; }
    public required string Status { get; set; }

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
