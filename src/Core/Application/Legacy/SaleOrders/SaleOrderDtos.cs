using Retailer.Application.Common.Models;
using Retailer.Application.Legacy.Common;
using Retailer.Domain.Common.Enums;

namespace Retailer.Application.Legacy.SaleOrders;

public class SaleOrderPagedListFilter : PaginationFilter
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? AccountId { get; set; }
    public string? VoucherNo { get; set; }
    public OrderStatus? Status { get; set; }
    public string? Search { get; set; }
}

public class SaleOrderListItemResponse
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string VoucherNo { get; set; } = default!;
    public string? AccountId { get; set; }
    public string? AccountTitle { get; set; }
    public DateOnly? ExpectedDeliveryDate { get; set; }
    public string? ReferenceNo { get; set; }
    public decimal Amount { get; set; }
    public decimal Discount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal AdvanceAmount { get; set; }
    public string? AdvanceVoucherNo { get; set; }
    public OrderStatus Status { get; set; }
    public decimal TotalQty { get; set; }
    public decimal FulfilledQty { get; set; }
    public int FulfillmentPercent { get; set; }
    public string? LinkedJobOrderVNo { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedOn { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedOn { get; set; }
}

public class SaleOrderDetailResponse : SaleOrderListItemResponse
{
    public string? Descr { get; set; }
    public string? NarrationId { get; set; }
    public string? NarrationTitle { get; set; }
    public string? Remarks { get; set; }
    public List<SaleOrderLineResponse> Lines { get; set; } = [];
    public List<LinkedVoucherSummary> LinkedSales { get; set; } = [];
}

public class SaleOrderLineResponse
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
    public decimal FulfilledQty { get; set; }
    public decimal RemainingQty => Math.Max(0, Qty - FulfilledQty);
    public decimal GrossRate { get; set; }
    public decimal Discount { get; set; }
    public decimal Carriage { get; set; }
    public decimal Amount { get; set; }
    public string? SecUnitId { get; set; }
    public decimal? SecQty { get; set; }
    public decimal? SecRate { get; set; }
    public string? Remarks { get; set; }
}

public class SaleOrderLineRequest
{
    public int Seq { get; set; }
    public string ItemId { get; set; } = default!;
    public string? UnitId { get; set; }
    public decimal? QtyInPack { get; set; }
    public decimal? Packing { get; set; }
    public decimal Qty { get; set; }
    public decimal GrossRate { get; set; }
    public decimal Discount { get; set; }
    public decimal Carriage { get; set; }
    public string? SecUnitId { get; set; }
    public decimal? SecQty { get; set; }
    public decimal? SecRate { get; set; }
    public string? Remarks { get; set; }
}

public class SaleOrderCreateRequest
{
    public DateOnly Date { get; set; }
    public string AccountId { get; set; } = default!;
    public DateOnly? ExpectedDeliveryDate { get; set; }
    public string? ReferenceNo { get; set; }
    public string? Descr { get; set; }
    public string? NarrationId { get; set; }
    public decimal Discount { get; set; }
    public string? Remarks { get; set; }
    public List<SaleOrderLineRequest> Lines { get; set; } = [];
}

public class SaleOrderUpdateRequest : SaleOrderCreateRequest
{
}

public class ConvertSaleOrderLineItem
{
    public int Seq { get; set; }
    public string ItemId { get; set; } = default!;
    public decimal Qty { get; set; }
    public decimal? Rate { get; set; }
    public decimal? Discount { get; set; }
    public decimal? Carriage { get; set; }
}

public class ConvertSaleOrderToSaleRequest
{
    public DateOnly Date { get; set; }
    public string? Description { get; set; }
    public string? Narration { get; set; }
    public decimal CashReceipt { get; set; }
    public decimal CashBack { get; set; }
    public string? JobOrderVNo { get; set; }
    public List<PaymentRecordRequest>? Payments { get; set; }
    public List<ConvertSaleOrderLineItem> Lines { get; set; } = [];
}

public class RecordOrderAdvanceRequest
{
    public DateOnly Date { get; set; }
    public string CashBankAccount { get; set; } = default!;
    public decimal Amount { get; set; }
    public string? Remarks { get; set; }
    public string? CheckNum { get; set; }
    public DateOnly? CheckDate { get; set; }
}

public class LinkedVoucherSummary
{
    public string VType { get; set; } = default!;
    public string VNo { get; set; } = default!;
    public DateOnly Date { get; set; }
    public string? AccountTitle { get; set; }
    public decimal Amount { get; set; }
    public string? Status { get; set; }
}
