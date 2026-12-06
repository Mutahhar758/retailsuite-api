using Retailer.Application.Common.Models;
using Retailer.Application.Legacy.Common;
using Retailer.Application.Legacy.SaleOrders;
using Retailer.Domain.Common.Enums;

namespace Retailer.Application.Legacy.JobOrders;

public class JobOrderPagedListFilter : PaginationFilter
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string? CustomerAccountId { get; set; }
    public string? AssignedToHrId { get; set; }
    public string? SaleOrderVNo { get; set; }
    public string? CurrentStage { get; set; }
    public JobOrderStatus? Status { get; set; }
    public JobOrderPriority? Priority { get; set; }
    public string? Search { get; set; }
}

public class JobOrderListItemResponse
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string VoucherNo { get; set; } = default!;
    public string Title { get; set; } = default!;
    public string? CustomerAccountId { get; set; }
    public string? CustomerName { get; set; }
    public string? SaleOrderVNo { get; set; }
    public string? AssignedToHrId { get; set; }
    public string? AssignedToName { get; set; }
    public JobOrderPriority Priority { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? TargetDeliveryDate { get; set; }
    public DateOnly? ActualDeliveryDate { get; set; }
    public JobOrderStatus Status { get; set; }
    public string CurrentStage { get; set; } = default!;
    public int ProgressPercent { get; set; }
    public decimal TotalOrderedQty { get; set; }
    public decimal TotalProcuredQty { get; set; }
    public decimal TotalReceivedQty { get; set; }
    public decimal TotalDeliveredQty { get; set; }
    public decimal EstimatedRevenue { get; set; }
    public decimal EstimatedCost { get; set; }
    public decimal TotalExpenses { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovedOn { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime CreatedOn { get; set; }
}

public class JobOrderDetailResponse : JobOrderListItemResponse
{
    public string? Remarks { get; set; }
    public List<JobOrderItemResponse> Items { get; set; } = [];
    public List<JobOrderProgressLogResponse> ProgressLogs { get; set; } = [];
    public List<JobOrderExpenseResponse> Expenses { get; set; } = [];
    public List<LinkedVoucherSummary> LinkedPurchaseOrders { get; set; } = [];
    public List<LinkedVoucherSummary> LinkedPurchases { get; set; } = [];
    public List<LinkedVoucherSummary> LinkedSales { get; set; } = [];
}

public class JobOrderItemResponse
{
    public int Id { get; set; }
    public int Seq { get; set; }
    public string ItemId { get; set; } = default!;
    public string? ItemName { get; set; }
    public string? ItemCode { get; set; }
    public string? UnitId { get; set; }
    public string? UnitTitle { get; set; }
    public decimal OrderedQty { get; set; }
    public decimal ProcuredQty { get; set; }
    public decimal ReceivedQty { get; set; }
    public decimal DeliveredQty { get; set; }
    public decimal PendingDeliveryQty => Math.Max(0, OrderedQty - DeliveredQty);
    public decimal PendingProcurementQty => Math.Max(0, OrderedQty - ProcuredQty);
    public decimal SaleRate { get; set; }
    public decimal EstimatedCostRate { get; set; }
    public string? Remarks { get; set; }
}

public class JobOrderProgressLogResponse
{
    public int Id { get; set; }
    public DateTime LogDate { get; set; }
    public string Stage { get; set; } = default!;
    public int ProgressPercent { get; set; }
    public string EventType { get; set; } = default!;
    public string? LinkedVType { get; set; }
    public string? LinkedVNo { get; set; }
    public string? Remarks { get; set; }
    public string LoggedBy { get; set; } = default!;
}

public class JobOrderExpenseResponse
{
    public int Id { get; set; }
    public int Seq { get; set; }
    public string Title { get; set; } = default!;
    public string? ExpenseAccountId { get; set; }
    public string? ExpenseAccountTitle { get; set; }
    public decimal Amount { get; set; }
    public string? VoucherNo { get; set; }
    public string? Remarks { get; set; }
}

public class JobOrderItemRequest
{
    public int Seq { get; set; }
    public string ItemId { get; set; } = default!;
    public string? UnitId { get; set; }
    public decimal OrderedQty { get; set; }
    public decimal SaleRate { get; set; }
    public decimal EstimatedCostRate { get; set; }
    public string? Remarks { get; set; }
}

public class JobOrderExpenseRequest
{
    public int Seq { get; set; }
    public string Title { get; set; } = default!;
    public string? ExpenseAccountId { get; set; }
    public decimal Amount { get; set; }
    public string? VoucherNo { get; set; }
    public string? Remarks { get; set; }
}

public class JobOrderCreateRequest
{
    public DateOnly Date { get; set; }
    public string Title { get; set; } = default!;
    public string? CustomerAccountId { get; set; }
    public string? SaleOrderVNo { get; set; }
    public string? AssignedToHrId { get; set; }
    public JobOrderPriority Priority { get; set; } = JobOrderPriority.Normal;
    public DateOnly? StartDate { get; set; }
    public DateOnly? TargetDeliveryDate { get; set; }
    public string? CurrentStage { get; set; }
    public string? Remarks { get; set; }
    public List<JobOrderItemRequest> Items { get; set; } = [];
    public List<JobOrderExpenseRequest> Expenses { get; set; } = [];
}

public class JobOrderUpdateRequest : JobOrderCreateRequest
{
}

public class CreateJobOrderFromSaleOrderRequest
{
    public string? Title { get; set; }
    public string? AssignedToHrId { get; set; }
    public JobOrderPriority Priority { get; set; } = JobOrderPriority.Normal;
    public DateOnly? StartDate { get; set; }
    public DateOnly? TargetDeliveryDate { get; set; }
    public string? Remarks { get; set; }
}

public class CreateJobOrderFromPurchaseOrderRequest : CreateJobOrderFromSaleOrderRequest
{
    public string? CustomerAccountId { get; set; }
}

public class JobOrderStageUpdateRequest
{
    public string Stage { get; set; } = default!;
    public int? ProgressPercent { get; set; }
    public JobOrderStatus? Status { get; set; }
    public string? Remarks { get; set; }
}

public class CreatePoFromJobOrderLineItem
{
    public string ItemId { get; set; } = default!;
    public string? UnitId { get; set; }
    public decimal Qty { get; set; }
    public decimal Rate { get; set; }
    public string? Remarks { get; set; }
}

public class CreatePoFromJobOrderRequest
{
    public DateOnly Date { get; set; }
    public string VendorAccountId { get; set; } = default!;
    public DateOnly? ExpectedDate { get; set; }
    public string? ReferenceNo { get; set; }
    public string? Remarks { get; set; }
    public bool AutoApprove { get; set; }
    public List<CreatePoFromJobOrderLineItem> Lines { get; set; } = [];
}

public class ConvertJobOrderToSaleRequest
{
    public DateOnly Date { get; set; }
    public string? CustomerAccountId { get; set; }
    public string? Description { get; set; }
    public string? Narration { get; set; }
    public decimal CashReceipt { get; set; }
    public decimal CashBack { get; set; }
    public List<PaymentRecordRequest>? Payments { get; set; }
    public List<ConvertSaleOrderLineItem> Lines { get; set; } = [];
}
