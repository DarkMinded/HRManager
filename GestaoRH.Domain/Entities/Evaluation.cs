using System.ComponentModel.DataAnnotations;

namespace GestaoRH.Domain.Entities;

public class Evaluation
{
    [Key]
    public int Id { get; set; }

    public required string Period { get; set; }
    public required string Evaluator { get; set; }
    public string? Notes { get; set; }
    public string? Comments { get; set; }

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
