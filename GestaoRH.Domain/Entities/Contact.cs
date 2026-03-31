using System.ComponentModel.DataAnnotations;

namespace GestaoRH.Domain.Entities;

public class Contact
{
    [Key]
    public long Id { get; set; }

    [Required]
    public required string Type { get; set; }

    [Required]
    public required string Value { get; set; }

    public bool IsPrimary { get; set; }

    public long PersonId { get; set; }
    public Person? Person { get; set; }
}
