using System.ComponentModel.DataAnnotations;

namespace HRManager.Domain.Entities;

public class Contract
{
    [Key]
    public long Id { get; set; }

    public required string RelativePath { get; set; }
    public required string MimeType { get; set; }
    public DateTime LastSaved { get; set; }

    public long EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
