using System.ComponentModel.DataAnnotations.Schema;
using Retailer.Domain.Common.Enums;

namespace Retailer.Domain.Legacy;

[Table("JobOrder")]
public class JobOrder : AuditableEntity, IAggregateRoot
{
    public DateOnly VDate { get; set; }
    public TimeOnly VTime { get; set; }
    public string VType { get; set; } = "JO";
    public string VNo { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string? CustomerAccountId { get; set; }
    public string? SaleOrderVNo { get; set; }
    public string? AssignedToHrId { get; set; }
    public JobOrderPriority Priority { get; set; } = JobOrderPriority.Normal;
    public DateOnly? StartDate { get; set; }
    public DateOnly? TargetDeliveryDate { get; set; }
    public DateOnly? ActualDeliveryDate { get; set; }
    public JobOrderStatus Status { get; set; } = JobOrderStatus.Draft;
    public string CurrentStage { get; set; } = "Order Confirmed";
    public int ProgressPercent { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedOn { get; set; }
    public string? Remarks { get; set; }

    public ChartOfAccount? CustomerAccount { get; set; }
    public HrInfo? AssignedTo { get; set; }
    public ICollection<JobOrderItem> Details { get; set; } = new List<JobOrderItem>();
    public ICollection<JobOrderProgressLog> ProgressLogs { get; set; } = new List<JobOrderProgressLog>();
    public ICollection<JobOrderExpense> Expenses { get; set; } = new List<JobOrderExpense>();
}
