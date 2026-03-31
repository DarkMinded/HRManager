using System.ComponentModel.DataAnnotations;

namespace GestaoRH.Domain.Entities;

public class Salary
{
    [Key]
    public int Id { get; set; }

    public DateTime ReferenceDate { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal MealAllowance { get; set; }
    public decimal TransportationAllowance { get; set; }
    public decimal OtherBenefits { get; set; }
    public decimal Deductions { get; set; }
    public decimal NetSalary { get; set; }

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
