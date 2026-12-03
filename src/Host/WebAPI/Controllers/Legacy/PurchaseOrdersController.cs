using Retailer.Application.Legacy.PurchaseOrders;
using Retailer.Application.Legacy.SaleOrders;
using Retailer.Infrastructure.Auth.Permissions;
using Retailer.Infrastructure.Common.Extensions;
using Retailer.Shared.Authorization;

namespace Retailer.Host.Controllers.Legacy;

public class PurchaseOrdersController : VersionNeutralApiController
{
    private readonly IPurchaseOrderService _service;

    public PurchaseOrdersController(IPurchaseOrderService service)
    {
        _service = service;
    }

    [HttpGet("paged")]
    [MustHavePermission(AppAction.View, AppResource.PurchaseOrders)]
    [OpenApiOperation("Get paginated purchase order list.", "")]
    public async Task<HttpResponseDto<PaginationResponse<PurchaseOrderListItemResponse>>> GetPagedListAsync(
        [FromQuery] PurchaseOrderPagedListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetPagedListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("{voucherNo}")]
    [MustHavePermission(AppAction.View, AppResource.PurchaseOrders)]
    [OpenApiOperation("Get purchase order detail.", "")]
    public async Task<HttpResponseDto<PurchaseOrderDetailResponse>> GetDetailAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetDetailAsync(voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost]
    [MustHavePermission(AppAction.Create, AppResource.PurchaseOrders)]
    [OpenApiOperation("Create a new purchase order.", "")]
    public async Task<HttpResponseDto<string>> CreateAsync(
        PurchaseOrderCreateRequest request,
        CancellationToken cancellationToken)
    {
        var voucherNo = await _service.CreateAsync(request, cancellationToken);
        return voucherNo.ToInformationResponse("Purchase Order created.");
    }

    [HttpPut("{voucherNo}")]
    [MustHavePermission(AppAction.Update, AppResource.PurchaseOrders)]
    [OpenApiOperation("Update an existing purchase order.", "")]
    public async Task<HttpResponseDto<string>> UpdateAsync(
        string voucherNo,
        PurchaseOrderUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _service.UpdateAsync(voucherNo, request, cancellationToken);
        return "Purchase Order updated.".ToInformationResponse("Purchase Order updated.");
    }

    [HttpDelete("{voucherNo}")]
    [MustHavePermission(AppAction.Delete, AppResource.PurchaseOrders)]
    [OpenApiOperation("Delete a purchase order.", "")]
    public async Task<HttpResponseDto<string>> DeleteAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(voucherNo, cancellationToken);
        return "Purchase Order deleted.".ToInformationResponse("Purchase Order deleted.");
    }

    [HttpPost("{voucherNo}/approve")]
    [MustHavePermission(AppAction.Approve, AppResource.PurchaseOrders)]
    [OpenApiOperation("Approve a draft purchase order.", "")]
    public async Task<HttpResponseDto<string>> ApproveAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        await _service.ApproveAsync(voucherNo, cancellationToken);
        return "Purchase Order approved.".ToInformationResponse("Purchase Order approved.");
    }

    [HttpPost("{voucherNo}/cancel")]
    [MustHavePermission(AppAction.Update, AppResource.PurchaseOrders)]
    [OpenApiOperation("Cancel a purchase order.", "")]
    public async Task<HttpResponseDto<string>> CancelAsync(
        string voucherNo,
        [FromQuery] string? reason,
        CancellationToken cancellationToken)
    {
        await _service.CancelAsync(voucherNo, reason, cancellationToken);
        return "Purchase Order cancelled.".ToInformationResponse("Purchase Order cancelled.");
    }

    [HttpPost("{voucherNo}/close")]
    [MustHavePermission(AppAction.Update, AppResource.PurchaseOrders)]
    [OpenApiOperation("Close a purchase order.", "")]
    public async Task<HttpResponseDto<string>> CloseAsync(
        string voucherNo,
        [FromQuery] string? reason,
        CancellationToken cancellationToken)
    {
        await _service.CloseAsync(voucherNo, reason, cancellationToken);
        return "Purchase Order closed.".ToInformationResponse("Purchase Order closed.");
    }

    [HttpPost("{voucherNo}/convert-to-purchase")]
    [MustHavePermission(AppAction.Create, AppResource.Purchases)]
    [OpenApiOperation("Receive full or partial purchase order quantities into a Purchase voucher.", "")]
    public async Task<HttpResponseDto<string>> ConvertToPurchaseAsync(
        string voucherNo,
        ConvertPurchaseOrderToPurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var purchaseVNo = await _service.ConvertToPurchaseAsync(voucherNo, request, cancellationToken);
        return purchaseVNo.ToInformationResponse("Purchase created from Purchase Order.");
    }

    [HttpPost("{voucherNo}/advance")]
    [MustHavePermission(AppAction.Create, AppResource.PaymentVouchers)]
    [OpenApiOperation("Record an advance payment voucher against a purchase order.", "")]
    public async Task<HttpResponseDto<string>> RecordAdvanceAsync(
        string voucherNo,
        RecordOrderAdvanceRequest request,
        CancellationToken cancellationToken)
    {
        var pvNo = await _service.RecordAdvanceAsync(voucherNo, request, cancellationToken);
        return pvNo.ToInformationResponse("Advance payment recorded.");
    }
}
