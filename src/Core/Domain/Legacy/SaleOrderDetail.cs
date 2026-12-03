using System.ComponentModel.DataAnnotations.Schema;

namespace Retailer.Domain.Legacy;

[Table("SaleOrderDetail")]
public class SaleOrderDetail : AuditableEntity, IAggregateRoot
{
    public int SaleOrderMasterId { get; set; }
    public string VType { get; set; } = "SO";
    public string VNo { get; set; } = default!;
    public int Seq { get; set; }
    public string ItemId { get; set; } = default!;
    public string? UnitId { get; set; }
    public decimal? QtyInPack { get; set; }
    public decimal? Packing { get; set; }
    public decimal Qty { get; set; }
    public decimal FulfilledQty { get; set; }
    public decimal GrossRate { get; set; }
    public decimal Discount { get; set; }
    public decimal Carriage { get; set; }
    public decimal Amount { get; set; }
    public string? SecUnitId { get; set; }
    public decimal? SecQty { get; set; }
    public decimal? SecRate { get; set; }
    public string? Remarks { get; set; }

    public SaleOrderMaster? SaleOrderMaster { get; set; }
    public ItemDetail? Item { get; set; }
    public Unit? Unit { get; set; }
    public Unit? SecUnit { get; set; }
}
