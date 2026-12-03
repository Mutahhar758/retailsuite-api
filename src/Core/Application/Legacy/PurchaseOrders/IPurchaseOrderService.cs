using Retailer.Application.Common.Models;
using Retailer.Application.Legacy.SaleOrders;

namespace Retailer.Application.Legacy.PurchaseOrders;

public interface IPurchaseOrderService : ITransientService
{
    Task<PaginationResponse<PurchaseOrderListItemResponse>> GetPagedListAsync(PurchaseOrderPagedListFilter filter, CancellationToken cancellationToken);
    Task<PurchaseOrderDetailResponse> GetDetailAsync(string voucherNo, CancellationToken cancellationToken);
    Task<string> CreateAsync(PurchaseOrderCreateRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(string voucherNo, PurchaseOrderUpdateRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(string voucherNo, CancellationToken cancellationToken);
    Task ApproveAsync(string voucherNo, CancellationToken cancellationToken);
    Task CancelAsync(string voucherNo, string? reason, CancellationToken cancellationToken);
    Task CloseAsync(string voucherNo, string? reason, CancellationToken cancellationToken);
    Task<string> ConvertToPurchaseAsync(string voucherNo, ConvertPurchaseOrderToPurchaseRequest request, CancellationToken cancellationToken);
    Task<string> RecordAdvanceAsync(string voucherNo, RecordOrderAdvanceRequest request, CancellationToken cancellationToken);
}
