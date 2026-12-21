using System.ComponentModel.DataAnnotations;

namespace HRManager.Domain.Entities;

public class ContactType
{
    private ContactType() { }

    public ContactType(string name)
    {
        Name = name;
    }

    [Key]
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string Name { get; init; }
}
