namespace Retailer.Application.Legacy.Common;

public interface IOrderFulfillmentSyncService : ITransientService
{
    Task OnSaleDeletedAsync(string saleVNo, string? saleOrderVNo, string? jobOrderVNo, IReadOnlyList<(string ItemId, decimal Qty)> deletedLines, CancellationToken cancellationToken);
    Task OnPurchaseDeletedAsync(string purchaseVNo, string? purchaseOrderVNo, string? jobOrderVNo, IReadOnlyList<(string ItemId, decimal Qty)> deletedLines, CancellationToken cancellationToken);
    Task OnJobOrderPurchaseReceivedAsync(string jobOrderVNo, string purchaseVNo, string? purchaseOrderVNo, IReadOnlyList<(string ItemId, decimal Qty)> receivedLines, CancellationToken cancellationToken);
    Task OnJobOrderSaleDeliveredAsync(string jobOrderVNo, string saleVNo, string? saleOrderVNo, IReadOnlyList<(string ItemId, decimal Qty)> deliveredLines, CancellationToken cancellationToken);
}
