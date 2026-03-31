using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace GestaoRH.Domain.Entities;

public class Employee : Person
{
    public DateTime HireDate { get; set; }
    public DateTime? TerminationDate { get; set; }

    [ForeignKey("Position")]
    public int? PositionId { get; set; }
    public Position? Position { get; set; }

    [ForeignKey("Department")]
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public ICollection<Contract>? Contracts { get; set; }
    public ICollection<Training>? Trainings { get; set; }
    public ICollection<Evaluation>? Evaluations { get; set; }

    private Employee() { }

    [SetsRequiredMembers]
    public Employee(string name, DateTime birthDate)
        : base(name, birthDate)
    {
    }
}
