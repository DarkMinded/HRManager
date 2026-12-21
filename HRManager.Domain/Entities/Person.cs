using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace HRManager.Domain.Entities;

public abstract class Person
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    [Required]
    public required string Name { get; set; }

    public DateTime BirthDate { get; set; }
    public string? TaxId { get; set; }
    public string? SocialSecurityNumber { get; set; }

    public ICollection<Contact>? Contacts;

    protected Person() { }

    [SetsRequiredMembers]
    protected Person(string name, DateTime birthDate)
    {
        Name = name;
        BirthDate = birthDate;
    }
}
