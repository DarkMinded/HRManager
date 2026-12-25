using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class PositionApplicationStatus : Entity
{
    [ExcludeFromCodeCoverage]
    private PositionApplicationStatus()
    {
    }

    public PositionApplicationStatus(string name)
    {
        ChangeName(name);
    }

    public string Name { get; private set; } = string.Empty;

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Application status name is required.", nameof(name));

        Name = name.Trim();
    }
}
