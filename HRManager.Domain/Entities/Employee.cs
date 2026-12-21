using System.Diagnostics.CodeAnalysis;
using System.ComponentModel.DataAnnotations.Schema;
namespace HRManager.Domain.Entities;

public class Employee : Person
{
    public DateTime HireDate { get; private set; }
    public DateTime? TerminationDate { get; private set; }

    [ForeignKey("Position")]
    public Guid? PositionId { get; private set; }
    public Position? Position { get; private set; }

    [ForeignKey("Department")]
    public Guid? DepartmentId { get; private set; }
    public Department? Department { get; private set; }

    public ICollection<Contract> Contracts { get; private set; } = [];
    public ICollection<HREvent> Events { get; private set; } = [];
    public BaseSalary? BaseSalary { get; private set; }

    [ExcludeFromCodeCoverage]
    private Employee()
    {
    }

    public Employee(string name, DateTime birthDate, DateTime? hireDate = null)
        : base(name, birthDate)
    {
        HireDate = hireDate.HasValue ? NormalizeUtc(hireDate.Value) : DateTime.UtcNow;
    }

    public void AssignPosition(Position? position)
    {
        Position = position;
        PositionId = position?.Id;
    }

    public void AssignDepartment(Department? department)
    {
        Department = department;
        DepartmentId = department?.Id;
    }

    public void Terminate(DateTime terminationDate)
    {
        if (terminationDate.Date < HireDate.Date)
            throw new ArgumentException("Termination date cannot be before hire date.", nameof(terminationDate));

        TerminationDate = NormalizeUtc(terminationDate);
    }
}
