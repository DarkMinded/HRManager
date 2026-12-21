using System.ComponentModel.DataAnnotations;

namespace HRManager.Domain.Entities;

public class Document
{
    [Key]
    public Guid DocId { get; set; } = Guid.NewGuid();
    public required string FullPath { get; set; }
    public DateTime CreateDate { get; set; }
    public Guid CreatedById { get; set; }
    public DateTime LastModified{ get; set; }
    public Guid LastModifiedById { get; set; }
    public string? Notes { get; set; }

}
