using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public class JobRequestStatus : Entity
{
    [ExcludeFromCodeCoverage]
    private JobRequestStatus()
    {
    }

    public JobRequestStatus(string name)
    {
        ChangeName(name);
    }

    public string Name { get; private set; } = string.Empty;

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Job request status name is required.", nameof(name));

        Name = name.Trim();
    }
}
