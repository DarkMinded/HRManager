using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class TimesheetStatus : Entity
{
    [ExcludeFromCodeCoverage]
    private TimesheetStatus()
    {
    }

    public TimesheetStatus(string name)
    {
        ChangeName(name);
    }

    public string Name { get; private set; } = string.Empty;

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Timesheet status name is required.", nameof(name));

        Name = name.Trim();
    }
}
