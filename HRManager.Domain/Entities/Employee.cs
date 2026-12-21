using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class Employee : Person
{
    public DateTime HireDate { get; init; }
    public DateTime? TerminationDate { get; init; }

    [ForeignKey("Position")]
    public Guid? PositionId { get; init; }
    public Position? Position { get; init; }

    [ForeignKey("Department")]
    public Guid? DepartmentId { get; init; }
    public Department? Department { get; init; }

    public IEnumerable<Contract>? Contracts { get; init; }
    public ICollection<HREvent>? Events { get; init; }
    public IEnumerable<Contact>? Contacts { get; init; }
    public BaseSalary? BaseSalary { get; init; }

    private Employee()
    {
        Name = string.Empty;
    }

    [SetsRequiredMembers]
    public Employee(string name, DateTime birthDate)
        : base(name, birthDate)
    {
    }
}
