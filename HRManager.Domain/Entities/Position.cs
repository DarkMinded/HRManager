using System.Diagnostics.CodeAnalysis;
namespace HRManager.Domain.Entities;

public class Position : Entity
{
    [ExcludeFromCodeCoverage]
    private Position()
    {
    }

    public Position(string name, string description, int hierarchicalLevel = 0)
    {
        ChangeName(name);
        ChangeDescription(description);
        ChangeHierarchicalLevel(hierarchicalLevel);
    }

    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int HierarchicalLevel { get; private set; }

    public ICollection<Employee> Employees { get; private set; } = [];

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Position name is required.", nameof(name));

        Name = name.Trim();
    }

    public void ChangeDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Position description is required.", nameof(description));

        Description = description.Trim();
    }

    public void ChangeHierarchicalLevel(int hierarchicalLevel)
    {
        if (hierarchicalLevel < 0)
            throw new ArgumentOutOfRangeException(nameof(hierarchicalLevel), "Hierarchical level cannot be negative.");

        HierarchicalLevel = hierarchicalLevel;
    }
}
