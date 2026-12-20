namespace HRManager.Domain.Entities;

public class EventType
{
    public long Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required string Color { get; set; }
    public bool WithMoney { get; set; }

    public ICollection<Event>? Events { get; set; }
}
