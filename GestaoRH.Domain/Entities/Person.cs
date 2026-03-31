namespace GestaoRH.Domain.Entities;

public abstract class Person
{
    public Guid Id { get; protected set; }

    public required string Name { get; set; }

    public DateTime BirthDate { get; set; }
    public string? TaxId { get; set; }
    public string? SocialSecurityNumber { get; set; }

    public ICollection<Contact>? Contacts { get; set; }

    protected Person() { }

    protected Person(string name, DateTime birthDate)
    {
        Id = Guid.NewGuid();
        Name = name;
        BirthDate = birthDate;
    }
}
