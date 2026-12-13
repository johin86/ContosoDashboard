using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ContosoDashboard.Models;

public class DocumentActivity
{
    [Key] public long DocumentActivityId { get; set; }
    public int? DocumentId { get; set; }
    [Required] public int ActorUserId { get; set; }
    [Required, MaxLength(50)] public string Action { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string Outcome { get; set; } = string.Empty;
    [MaxLength(1000)] public string? Details { get; set; }
    public DateTime OccurredUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(64)] public string? PreviousHash { get; set; }
    [Required, MaxLength(64)] public string RecordHash { get; set; } = string.Empty;

    [ForeignKey(nameof(DocumentId))] public virtual Document? Document { get; set; }
    [ForeignKey(nameof(ActorUserId))] public virtual User Actor { get; set; } = null!;
}
