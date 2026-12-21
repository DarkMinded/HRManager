namespace HRManager.Domain.Entities;

public class HREventType
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required string Color { get; set; }
    public bool WithMoney { get; set; }

    public ICollection<HREvent>? Events { get; set; }
}
