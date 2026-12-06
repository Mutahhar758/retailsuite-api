using Retailer.Application.Common.Models;

namespace Retailer.Application.Legacy.JobOrders;

public interface IJobOrderService : ITransientService
{
    Task<PaginationResponse<JobOrderListItemResponse>> GetPagedListAsync(JobOrderPagedListFilter filter, CancellationToken cancellationToken);
    Task<JobOrderDetailResponse> GetDetailAsync(string voucherNo, CancellationToken cancellationToken);
    Task<string> CreateAsync(JobOrderCreateRequest request, CancellationToken cancellationToken);
    Task<string> CreateFromSaleOrderAsync(string saleOrderVNo, CreateJobOrderFromSaleOrderRequest? request, CancellationToken cancellationToken);
    Task<string> CreateFromPurchaseOrderAsync(string purchaseOrderVNo, CreateJobOrderFromPurchaseOrderRequest? request, CancellationToken cancellationToken);
    Task UpdateAsync(string voucherNo, JobOrderUpdateRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(string voucherNo, CancellationToken cancellationToken);
    Task ApproveAsync(string voucherNo, CancellationToken cancellationToken);
    Task UpdateStageAsync(string voucherNo, JobOrderStageUpdateRequest request, CancellationToken cancellationToken);
    Task<string> CreatePurchaseOrderAsync(string voucherNo, CreatePoFromJobOrderRequest request, CancellationToken cancellationToken);
    Task<string> ConvertToSaleAsync(string voucherNo, ConvertJobOrderToSaleRequest request, CancellationToken cancellationToken);
}
