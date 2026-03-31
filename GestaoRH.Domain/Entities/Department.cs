using System.ComponentModel.DataAnnotations.Schema;

namespace GestaoRH.Domain.Entities;

public class Department
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }

    public Guid? HeadOfDepartmentId { get; set; }
    public Employee? HeadOfDepartment { get; set; }

    public ICollection<Employee>? Employees { get; set; }
}
