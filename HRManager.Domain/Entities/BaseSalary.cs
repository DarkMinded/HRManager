using System.ComponentModel.DataAnnotations;

namespace HRManager.Domain.Entities;

public class BaseSalary
{
    [Key]
    public long Id { get; set; }

    public decimal Money { get; set; }

    public long EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
