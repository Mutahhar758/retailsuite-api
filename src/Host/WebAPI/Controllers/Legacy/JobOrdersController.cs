using Retailer.Application.Legacy.JobOrders;
using Retailer.Infrastructure.Auth.Permissions;
using Retailer.Infrastructure.Common.Extensions;
using Retailer.Shared.Authorization;

namespace Retailer.Host.Controllers.Legacy;

public class JobOrdersController : VersionNeutralApiController
{
    private readonly IJobOrderService _service;

    public JobOrdersController(IJobOrderService service)
    {
        _service = service;
    }

    [HttpGet("paged")]
    [MustHavePermission(AppAction.View, AppResource.JobOrders)]
    [OpenApiOperation("Get paginated job order list.", "")]
    public async Task<HttpResponseDto<PaginationResponse<JobOrderListItemResponse>>> GetPagedListAsync(
        [FromQuery] JobOrderPagedListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetPagedListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("{voucherNo}")]
    [MustHavePermission(AppAction.View, AppResource.JobOrders)]
    [OpenApiOperation("Get job order detail including items, linked POs/PUs/SLs, expenses, and progress timeline.", "")]
    public async Task<HttpResponseDto<JobOrderDetailResponse>> GetDetailAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _service.GetDetailAsync(voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost]
    [MustHavePermission(AppAction.Create, AppResource.JobOrders)]
    [OpenApiOperation("Create a new job order.", "")]
    public async Task<HttpResponseDto<string>> CreateAsync(
        JobOrderCreateRequest request,
        CancellationToken cancellationToken)
    {
        var voucherNo = await _service.CreateAsync(request, cancellationToken);
        return voucherNo.ToInformationResponse("Job Order created.");
    }

    [HttpPost("from-sale-order/{saleOrderVNo}")]
    [MustHavePermission(AppAction.Create, AppResource.JobOrders)]
    [OpenApiOperation("Create a job order pre-populated from an existing Sale Order.", "")]
    public async Task<HttpResponseDto<string>> CreateFromSaleOrderAsync(
        string saleOrderVNo,
        [FromBody] CreateJobOrderFromSaleOrderRequest? request,
        CancellationToken cancellationToken)
    {
        var voucherNo = await _service.CreateFromSaleOrderAsync(saleOrderVNo, request, cancellationToken);
        return voucherNo.ToInformationResponse("Job Order created from Sale Order.");
    }

    [HttpPost("from-purchase-order/{purchaseOrderVNo}")]
    [MustHavePermission(AppAction.Create, AppResource.JobOrders)]
    [OpenApiOperation("Create a job order pre-populated from an existing Purchase Order.", "")]
    public async Task<HttpResponseDto<string>> CreateFromPurchaseOrderAsync(
        string purchaseOrderVNo,
        [FromBody] CreateJobOrderFromPurchaseOrderRequest? request,
        CancellationToken cancellationToken)
    {
        var voucherNo = await _service.CreateFromPurchaseOrderAsync(purchaseOrderVNo, request, cancellationToken);
        return voucherNo.ToInformationResponse("Job Order created from Purchase Order.");
    }

    [HttpPut("{voucherNo}")]
    [MustHavePermission(AppAction.Update, AppResource.JobOrders)]
    [OpenApiOperation("Update an existing job order.", "")]
    public async Task<HttpResponseDto<string>> UpdateAsync(
        string voucherNo,
        JobOrderUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _service.UpdateAsync(voucherNo, request, cancellationToken);
        return "Job Order updated.".ToInformationResponse("Job Order updated.");
    }

    [HttpDelete("{voucherNo}")]
    [MustHavePermission(AppAction.Delete, AppResource.JobOrders)]
    [OpenApiOperation("Delete a job order.", "")]
    public async Task<HttpResponseDto<string>> DeleteAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        await _service.DeleteAsync(voucherNo, cancellationToken);
        return "Job Order deleted.".ToInformationResponse("Job Order deleted.");
    }

    [HttpPost("{voucherNo}/approve")]
    [MustHavePermission(AppAction.Approve, AppResource.JobOrders)]
    [OpenApiOperation("Approve a draft job order.", "")]
    public async Task<HttpResponseDto<string>> ApproveAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        await _service.ApproveAsync(voucherNo, cancellationToken);
        return "Job Order approved.".ToInformationResponse("Job Order approved.");
    }

    [HttpPatch("{voucherNo}/stage")]
    [MustHavePermission(AppAction.Update, AppResource.JobOrders)]
    [OpenApiOperation("Update the stage, progress percentage, or status of a job order.", "")]
    public async Task<HttpResponseDto<string>> UpdateStageAsync(
        string voucherNo,
        JobOrderStageUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _service.UpdateStageAsync(voucherNo, request, cancellationToken);
        return "Job Order progress updated.".ToInformationResponse("Job Order progress updated.");
    }

    [HttpPost("{voucherNo}/create-purchase-order")]
    [MustHavePermission(AppAction.Create, AppResource.PurchaseOrders)]
    [OpenApiOperation("Create a linked Purchase Order from a Job Order.", "")]
    public async Task<HttpResponseDto<string>> CreatePurchaseOrderAsync(
        string voucherNo,
        CreatePoFromJobOrderRequest request,
        CancellationToken cancellationToken)
    {
        var poVNo = await _service.CreatePurchaseOrderAsync(voucherNo, request, cancellationToken);
        return poVNo.ToInformationResponse("Purchase Order created from Job Order.");
    }

    [HttpPost("{voucherNo}/convert-to-sale")]
    [MustHavePermission(AppAction.Create, AppResource.Sales)]
    [OpenApiOperation("Deliver and bill full or partial quantities from a Job Order into a Sale voucher.", "")]
    public async Task<HttpResponseDto<string>> ConvertToSaleAsync(
        string voucherNo,
        ConvertJobOrderToSaleRequest request,
        CancellationToken cancellationToken)
    {
        var saleVNo = await _service.ConvertToSaleAsync(voucherNo, request, cancellationToken);
        return saleVNo.ToInformationResponse("Sale created from Job Order.");
    }
}
