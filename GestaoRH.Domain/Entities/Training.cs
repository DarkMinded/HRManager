using System.ComponentModel.DataAnnotations;

namespace GestaoRH.Domain.Entities;

public class Training
{
    [Key]
    public int Id { get; set; }

    public required string Topic { get; set; }
    public required string TrainingProvider { get; set; }
    public required string TrainingType { get; set; }
    public required string Modality { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool CertificateObtained { get; set; }
    public string? SkillsDescription { get; set; }

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
