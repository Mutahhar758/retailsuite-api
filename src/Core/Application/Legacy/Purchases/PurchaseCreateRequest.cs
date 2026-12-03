using Retailer.Application.Legacy.Common;

namespace Retailer.Application.Legacy.Purchases;

public class PurchaseCreateRequest
{
    public DateOnly Date { get; set; }
    public string Account { get; set; } = default!;
    public string? Description { get; set; }
    public string? Narration { get; set; }
    public decimal CashPaid { get; set; }
    public decimal CashBack { get; set; }
    public string? SellerCnic { get; set; }
    public string? SellerContact { get; set; }
    public List<PurchaseLineRequest> Lines { get; set; } = [];
    public List<PaymentRecordRequest>? Payments { get; set; }
    public string? PurchaseOrderVNo { get; set; }
    public string? JobOrderVNo { get; set; }
}
