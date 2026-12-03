using Retailer.Application.Common.Models;
using Retailer.Application.Legacy.Common;
using Retailer.Application.Legacy.SaleOrders;
using Retailer.Domain.Common.Enums;

namespace Retailer.Application.Legacy.PurchaseOrders;

public class PurchaseOrderPagedListFilter : PaginationFilter
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? AccountId { get; set; }
    public string? VoucherNo { get; set; }
    public string? JobOrderVNo { get; set; }
    public OrderStatus? Status { get; set; }
    public string? Search { get; set; }
}

public class PurchaseOrderListItemResponse
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string VoucherNo { get; set; } = default!;
    public string? AccountId { get; set; }
    public string? AccountTitle { get; set; }
    public DateOnly? ExpectedDate { get; set; }
    public string? ReferenceNo { get; set; }
    public string? JobOrderVNo { get; set; }
    public decimal Amount { get; set; }
    public decimal Discount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal AdvanceAmount { get; set; }
    public string? AdvanceVoucherNo { get; set; }
    public OrderStatus Status { get; set; }
    public decimal TotalQty { get; set; }
    public decimal ReceivedQty { get; set; }
    public int FulfillmentPercent { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedOn { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedOn { get; set; }
}

public class PurchaseOrderDetailResponse : PurchaseOrderListItemResponse
{
    public string? Descr { get; set; }
    public string? NarrationId { get; set; }
    public string? NarrationTitle { get; set; }
    public string? Remarks { get; set; }
    public List<PurchaseOrderLineResponse> Lines { get; set; } = [];
    public List<LinkedVoucherSummary> LinkedPurchases { get; set; } = [];
}

public class PurchaseOrderLineResponse
{
    public int Id { get; set; }
    public int Seq { get; set; }
    public string ItemId { get; set; } = default!;
    public string? ItemName { get; set; }
    public string? ItemCode { get; set; }
    public string? UnitId { get; set; }
    public string? UnitTitle { get; set; }
    public decimal? QtyInPack { get; set; }
    public decimal? Packing { get; set; }
    public decimal Qty { get; set; }
    public decimal ReceivedQty { get; set; }
    public decimal RemainingQty => Math.Max(0, Qty - ReceivedQty);
    public decimal Rate { get; set; }
    public decimal AddLess { get; set; }
    public decimal Amount { get; set; }
    public string? SecUnitId { get; set; }
    public decimal? SecQty { get; set; }
    public decimal? SecRate { get; set; }
    public string? Remarks { get; set; }
}

public class PurchaseOrderLineRequest
{
    public int Seq { get; set; }
    public string ItemId { get; set; } = default!;
    public string? UnitId { get; set; }
    public decimal? QtyInPack { get; set; }
    public decimal? Packing { get; set; }
    public decimal Qty { get; set; }
    public decimal Rate { get; set; }
    public decimal AddLess { get; set; }
    public string? SecUnitId { get; set; }
    public decimal? SecQty { get; set; }
    public decimal? SecRate { get; set; }
    public string? Remarks { get; set; }
}

public class PurchaseOrderCreateRequest
{
    public DateOnly Date { get; set; }
    public string AccountId { get; set; } = default!;
    public DateOnly? ExpectedDate { get; set; }
    public string? ReferenceNo { get; set; }
    public string? JobOrderVNo { get; set; }
    public string? Descr { get; set; }
    public string? NarrationId { get; set; }
    public decimal Discount { get; set; }
    public string? Remarks { get; set; }
    public List<PurchaseOrderLineRequest> Lines { get; set; } = [];
}

public class PurchaseOrderUpdateRequest : PurchaseOrderCreateRequest
{
}

public class ConvertPurchaseOrderLineItem
{
    public int Seq { get; set; }
    public string ItemId { get; set; } = default!;
    public decimal Qty { get; set; }
    public decimal? Rate { get; set; }
    public decimal? AddLess { get; set; }
}

public class ConvertPurchaseOrderToPurchaseRequest
{
    public DateOnly Date { get; set; }
    public string? Description { get; set; }
    public string? Narration { get; set; }
    public decimal CashPaid { get; set; }
    public decimal CashBack { get; set; }
    public List<PaymentRecordRequest>? Payments { get; set; }
    public List<ConvertPurchaseOrderLineItem> Lines { get; set; } = [];
}
