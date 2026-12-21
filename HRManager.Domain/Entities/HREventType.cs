using System.Diagnostics.CodeAnalysis;
namespace HRManager.Domain.Entities;

public class HREventType : Entity
{
    [ExcludeFromCodeCoverage]
    private HREventType()
    {
    }

    public HREventType(string name, string description, string color, bool withMoney = false)
    {
        ChangeName(name);
        ChangeDescription(description);
        ChangeColor(color);
        WithMoney = withMoney;
    }

    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Color { get; private set; } = string.Empty;
    public bool WithMoney { get; private set; }

    public ICollection<HREvent> Events { get; private set; } = [];

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Event type name is required.", nameof(name));

        Name = name.Trim();
    }

    public void ChangeDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Event type description is required.", nameof(description));

        Description = description.Trim();
    }

    public void ChangeColor(string color)
    {
        if (string.IsNullOrWhiteSpace(color))
            throw new ArgumentException("Event type color is required.", nameof(color));

        Color = color.Trim();
    }

    public void SetWithMoney(bool withMoney)
    {
        WithMoney = withMoney;
    }
}
