using System.ComponentModel.DataAnnotations.Schema;
using Retailer.Domain.Common.Enums;

namespace Retailer.Domain.Legacy;

[Table("PurchaseOrderMaster")]
public class PurchaseOrderMaster : AuditableEntity, IAggregateRoot
{
    public DateOnly VDate { get; set; }
    public TimeOnly VTime { get; set; }
    public string VType { get; set; } = "PO";
    public string VNo { get; set; } = default!;
    public string? AccountId { get; set; }
    public DateOnly? ExpectedDate { get; set; }
    public string? ReferenceNo { get; set; }
    public string? JobOrderVNo { get; set; }
    public string? Descr { get; set; }
    public string? NarrationId { get; set; }
    public decimal Amount { get; set; }
    public decimal Discount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal AdvanceAmount { get; set; }
    public string? AdvanceVoucherNo { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Draft;
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedOn { get; set; }
    public string? Remarks { get; set; }

    public ChartOfAccount? Account { get; set; }
    public Narration? Narration { get; set; }
    public ICollection<PurchaseOrderDetail> Details { get; set; } = new List<PurchaseOrderDetail>();
}
