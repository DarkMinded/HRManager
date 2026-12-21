using System.Diagnostics.CodeAnalysis;
namespace HRManager.Domain.Entities;

public class Department : Entity
{
    [ExcludeFromCodeCoverage]
    private Department()
    {
    }

    public Department(string name, string description)
    {
        ChangeName(name);
        ChangeDescription(description);
    }

    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    public Guid? HeadOfDepartmentId { get; private set; }
    public Employee? HeadOfDepartment { get; private set; }

    public ICollection<Employee> Employees { get; private set; } = [];

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Department name is required.", nameof(name));

        Name = name.Trim();
    }

    public void ChangeDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Department description is required.", nameof(description));

        Description = description.Trim();
    }

    public void AssignHeadOfDepartment(Employee? headOfDepartment)
    {
        HeadOfDepartment = headOfDepartment;
        HeadOfDepartmentId = headOfDepartment?.Id;
    }
}
