using System.ComponentModel.DataAnnotations.Schema;

namespace Retailer.Domain.Legacy;

[Table("PurchaseOrderDetail")]
public class PurchaseOrderDetail : AuditableEntity, IAggregateRoot
{
    public int PurchaseOrderMasterId { get; set; }
    public string VType { get; set; } = "PO";
    public string VNo { get; set; } = default!;
    public int Seq { get; set; }
    public string ItemId { get; set; } = default!;
    public string? UnitId { get; set; }
    public decimal? QtyInPack { get; set; }
    public decimal? Packing { get; set; }
    public decimal Qty { get; set; }
    public decimal ReceivedQty { get; set; }
    public decimal Rate { get; set; }
    public decimal AddLess { get; set; }
    public decimal Amount { get; set; }
    public string? SecUnitId { get; set; }
    public decimal? SecQty { get; set; }
    public decimal? SecRate { get; set; }
    public string? Remarks { get; set; }

    public PurchaseOrderMaster? PurchaseOrderMaster { get; set; }
    public ItemDetail? Item { get; set; }
    public Unit? Unit { get; set; }
    public Unit? SecUnit { get; set; }
}
