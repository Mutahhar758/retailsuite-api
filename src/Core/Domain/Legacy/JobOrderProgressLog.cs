using System.ComponentModel.DataAnnotations.Schema;

namespace Retailer.Domain.Legacy;

[Table("JobOrderProgressLog")]
public class JobOrderProgressLog : AuditableEntity, IAggregateRoot
{
    public int JobOrderId { get; set; }
    public DateTime LogDate { get; set; }
    public string Stage { get; set; } = default!;
    public int ProgressPercent { get; set; }
    public string EventType { get; set; } = "StageUpdate";
    public string? LinkedVType { get; set; }
    public string? LinkedVNo { get; set; }
    public string? Remarks { get; set; }
    public string LoggedBy { get; set; } = default!;

    public JobOrder? JobOrder { get; set; }
}
