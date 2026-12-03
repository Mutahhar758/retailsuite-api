using Retailer.Application.Common.Models;

namespace Retailer.Application.Legacy.SaleOrders;

public interface ISaleOrderService : ITransientService
{
    Task<PaginationResponse<SaleOrderListItemResponse>> GetPagedListAsync(SaleOrderPagedListFilter filter, CancellationToken cancellationToken);
    Task<SaleOrderDetailResponse> GetDetailAsync(string voucherNo, CancellationToken cancellationToken);
    Task<string> CreateAsync(SaleOrderCreateRequest request, CancellationToken cancellationToken);
    Task UpdateAsync(string voucherNo, SaleOrderUpdateRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(string voucherNo, CancellationToken cancellationToken);
    Task ApproveAsync(string voucherNo, CancellationToken cancellationToken);
    Task CancelAsync(string voucherNo, string? reason, CancellationToken cancellationToken);
    Task CloseAsync(string voucherNo, string? reason, CancellationToken cancellationToken);
    Task<string> ConvertToSaleAsync(string voucherNo, ConvertSaleOrderToSaleRequest request, CancellationToken cancellationToken);
    Task<string> RecordAdvanceAsync(string voucherNo, RecordOrderAdvanceRequest request, CancellationToken cancellationToken);
}
