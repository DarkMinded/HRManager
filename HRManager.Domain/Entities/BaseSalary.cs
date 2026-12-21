using System.ComponentModel.DataAnnotations;

namespace HRManager.Domain.Entities;

public class BaseSalary
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public decimal Money { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public Guid ContractId { get; set; }
    public Contract Contract { get; set; } = null!;
}
