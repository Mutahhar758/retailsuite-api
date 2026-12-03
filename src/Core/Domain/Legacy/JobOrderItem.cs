using System.ComponentModel.DataAnnotations.Schema;

namespace Retailer.Domain.Legacy;

[Table("JobOrderItem")]
public class JobOrderItem : AuditableEntity, IAggregateRoot
{
    public int JobOrderId { get; set; }
    public string VType { get; set; } = "JO";
    public string VNo { get; set; } = default!;
    public int Seq { get; set; }
    public string ItemId { get; set; } = default!;
    public string? UnitId { get; set; }
    public decimal OrderedQty { get; set; }
    public decimal ProcuredQty { get; set; }
    public decimal ReceivedQty { get; set; }
    public decimal DeliveredQty { get; set; }
    public decimal SaleRate { get; set; }
    public decimal EstimatedCostRate { get; set; }
    public string? Remarks { get; set; }

    public JobOrder? JobOrder { get; set; }
    public ItemDetail? Item { get; set; }
    public Unit? Unit { get; set; }
}
