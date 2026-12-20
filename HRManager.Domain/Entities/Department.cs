namespace HRManager.Domain.Entities;

public class Department
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }

    public long? HeadOfDepartmentId { get; set; }
    public Employee? HeadOfDepartment { get; set; }

    public ICollection<Employee>? Employees { get; set; }
}
