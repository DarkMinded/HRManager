using System.Diagnostics.CodeAnalysis;
namespace HRManager.Domain.Entities;

public class ContactType : Entity
{
    [ExcludeFromCodeCoverage]
    private ContactType()
    {
    }

    public ContactType(string name)
    {
        ChangeName(name);
    }

    public string Name { get; private set; } = string.Empty;

    public void ChangeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Contact type name is required.", nameof(name));

        Name = name.Trim();
    }
}
