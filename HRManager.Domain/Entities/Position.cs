namespace HRManager.Domain.Entities;

public class Position
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public int HierarchicalLevel { get; set; }

    public ICollection<Employee>? Employees { get; set; }
}
