using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class Employee : Person
{
    public DateTime HireDate { get; set; }
    public DateTime? TerminationDate { get; set; }

    [ForeignKey("Position")]
    public long? PositionId { get; set; }
    public Position? Position { get; set; }

    [ForeignKey("Department")]
    public long? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public ICollection<Contract>? Contracts { get; set; }
    public ICollection<Event>? Events { get; set; }
    public ICollection<Contact>? Contacts { get; set; }
    public BaseSalary? BaseSalary { get; set; }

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
