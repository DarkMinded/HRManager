namespace HRManager.Domain.Entities;

public class Department
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string Description { get; set; }

    public Guid? HeadOfDepartmentId { get; set; }
    public Employee? HeadOfDepartment { get; set; }

    public ICollection<Employee>? Employees { get; set; }
}
