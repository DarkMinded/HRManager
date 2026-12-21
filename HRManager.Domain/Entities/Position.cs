namespace HRManager.Domain.Entities;

public class Position
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string Description { get; set; }
    public int HierarchicalLevel { get; set; }

    public ICollection<Employee>? Employees { get; set; }
}
