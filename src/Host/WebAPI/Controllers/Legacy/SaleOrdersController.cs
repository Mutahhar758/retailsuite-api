using Retailer.Application.Legacy.SaleOrders;
using Retailer.Infrastructure.Auth.Permissions;
using Retailer.Infrastructure.Common.Extensions;
using Retailer.Shared.Authorization;

namespace Retailer.Host.Controllers.Legacy;

public class SaleOrdersController : VersionNeutralApiController
{
    private readonly ISaleOrderService _service;

    public SaleOrdersController(ISaleOrderService service)
    {
        _service = service;
    }

    [HttpGet("paged")]
    [MustHavePermission(AppAction.View, AppResource.SaleOrders)]
    [OpenApiOperation("Get paginated sale order list.", "")]
    public async Task<HttpResponseDto<PaginationResponse<SaleOrderListItemResponse>>> GetPagedListAsync(
        [FromQuery] SaleOrderPagedListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetPagedListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("{voucherNo}")]
    [MustHavePermission(AppAction.View, AppResource.SaleOrders)]
    [OpenApiOperation("Get sale order detail.", "")]
    public async Task<HttpResponseDto<SaleOrderDetailResponse>> GetDetailAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetDetailAsync(voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost]
    [MustHavePermission(AppAction.Create, AppResource.SaleOrders)]
    [OpenApiOperation("Create a new sale order.", "")]
    public async Task<HttpResponseDto<string>> CreateAsync(
        SaleOrderCreateRequest request,
        CancellationToken cancellationToken)
    {
        var voucherNo = await _service.CreateAsync(request, cancellationToken);
        return voucherNo.ToInformationResponse("Sale Order created.");
    }

    [HttpPut("{voucherNo}")]
    [MustHavePermission(AppAction.Update, AppResource.SaleOrders)]
    [OpenApiOperation("Update an existing sale order.", "")]
    public async Task<HttpResponseDto<string>> UpdateAsync(
        string voucherNo,
        SaleOrderUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _service.UpdateAsync(voucherNo, request, cancellationToken);
        return "Sale Order updated.".ToInformationResponse("Sale Order updated.");
    }

    [HttpDelete("{voucherNo}")]
    [MustHavePermission(AppAction.Delete, AppResource.SaleOrders)]
    [OpenApiOperation("Delete a sale order.", "")]
    public async Task<HttpResponseDto<string>> DeleteAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(voucherNo, cancellationToken);
        return "Sale Order deleted.".ToInformationResponse("Sale Order deleted.");
    }

    [HttpPost("{voucherNo}/approve")]
    [MustHavePermission(AppAction.Approve, AppResource.SaleOrders)]
    [OpenApiOperation("Approve a draft sale order.", "")]
    public async Task<HttpResponseDto<string>> ApproveAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        await _service.ApproveAsync(voucherNo, cancellationToken);
        return "Sale Order approved.".ToInformationResponse("Sale Order approved.");
    }

    [HttpPost("{voucherNo}/cancel")]
    [MustHavePermission(AppAction.Update, AppResource.SaleOrders)]
    [OpenApiOperation("Cancel a sale order.", "")]
    public async Task<HttpResponseDto<string>> CancelAsync(
        string voucherNo,
        [FromQuery] string? reason,
        CancellationToken cancellationToken)
    {
        await _service.CancelAsync(voucherNo, reason, cancellationToken);
        return "Sale Order cancelled.".ToInformationResponse("Sale Order cancelled.");
    }

    [HttpPost("{voucherNo}/close")]
    [MustHavePermission(AppAction.Update, AppResource.SaleOrders)]
    [OpenApiOperation("Close a sale order.", "")]
    public async Task<HttpResponseDto<string>> CloseAsync(
        string voucherNo,
        [FromQuery] string? reason,
        CancellationToken cancellationToken)
    {
        await _service.CloseAsync(voucherNo, reason, cancellationToken);
        return "Sale Order closed.".ToInformationResponse("Sale Order closed.");
    }

    [HttpPost("{voucherNo}/convert-to-sale")]
    [MustHavePermission(AppAction.Create, AppResource.Sales)]
    [OpenApiOperation("Convert full or partial sale order quantities into a Sale voucher.", "")]
    public async Task<HttpResponseDto<string>> ConvertToSaleAsync(
        string voucherNo,
        ConvertSaleOrderToSaleRequest request,
        CancellationToken cancellationToken)
    {
        var saleVNo = await _service.ConvertToSaleAsync(voucherNo, request, cancellationToken);
        return saleVNo.ToInformationResponse("Sale created from Sale Order.");
    }

    [HttpPost("{voucherNo}/advance")]
    [MustHavePermission(AppAction.Create, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Record an advance receipt voucher against a sale order.", "")]
    public async Task<HttpResponseDto<string>> RecordAdvanceAsync(
        string voucherNo,
        RecordOrderAdvanceRequest request,
        CancellationToken cancellationToken)
    {
        var rvNo = await _service.RecordAdvanceAsync(voucherNo, request, cancellationToken);
        return rvNo.ToInformationResponse("Advance receipt recorded.");
    }
}
