using Retailer.Application.Common.Interfaces;
using Retailer.Application.Legacy.Common;
using Retailer.Application.Legacy.Sales;
using Retailer.Application.Legacy.VoucherAttachments;
using Retailer.Infrastructure.Common.Extensions;
using Retailer.Infrastructure.Auth.Permissions;
using Retailer.Shared.Authorization;

namespace Retailer.Host.Controllers.Legacy;

public class SalesController : VersionNeutralApiController
{
    private const string VType = "SL";
    private readonly ISaleService _saleService;
    private readonly IVoucherAttachmentService _attachmentService;

    public SalesController(ISaleService saleService, IVoucherAttachmentService attachmentService)
    {
        _saleService = saleService;
        _attachmentService = attachmentService;
    }

    [HttpGet]
    [Obsolete("Unpaginated list endpoint. Use /paged instead; this will be removed.")]
    [MustHavePermission(AppAction.View, AppResource.Sales)]
    [OpenApiOperation("Get sale voucher list.", "")]
    public async Task<HttpResponseDto<List<SaleResponse>>> GetListAsync(
        [FromQuery] SaleListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _saleService.GetListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("paged")]
    [MustHavePermission(AppAction.View, AppResource.Sales)]
    [OpenApiOperation("Get sale voucher list (paginated).", "Server-side pagination. Supports pageNumber, pageSize, fromDate, toDate, account, voucherNo.")]
    public async Task<HttpResponseDto<PaginationResponse<SaleResponse>>> GetPagedListAsync(
        [FromQuery] SalePagedListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _saleService.GetPagedListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("customer-history")]
    [MustHavePermission(AppAction.View, AppResource.Sales)]
    [OpenApiOperation("Get last sale price and recent sales for customer and item.", "")]
    public async Task<HttpResponseDto<CustomerItemPriceHistoryResponse>> GetCustomerHistoryAsync(
        [FromQuery] string accountId,
        [FromQuery] string itemId,
        CancellationToken cancellationToken)
    {
        var result = await _saleService.GetCustomerItemHistoryAsync(accountId, itemId, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("{voucherNo}")]
    [MustHavePermission(AppAction.View, AppResource.Sales)]
    [OpenApiOperation("Get sale voucher detail.", "")]
    public async Task<HttpResponseDto<List<SaleLineResponse>>> GetDetailAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _saleService.GetDetailAsync(voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("{voucherNo}/payments")]
    [MustHavePermission(AppAction.View, AppResource.Sales)]
    [OpenApiOperation("Get payment entries for a sale voucher.", "")]
    public async Task<HttpResponseDto<List<PaymentRecordResponse>>> GetPaymentsAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _saleService.GetPaymentsAsync(voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost]
    [MustHavePermission(AppAction.Create, AppResource.Sales)]
    [OpenApiOperation("Create a new sale voucher.", "")]
    public async Task<HttpResponseDto<string>> CreateAsync(SaleCreateRequest request, CancellationToken cancellationToken)
    {
        var voucherNo = await _saleService.CreateAsync(request, cancellationToken);
        return voucherNo.ToInformationResponse("Sale created.");
    }

    [HttpPut("{voucherNo}")]
    [MustHavePermission(AppAction.Update, AppResource.Sales)]
    [OpenApiOperation("Update an existing sale voucher.", "")]
    public async Task<HttpResponseDto<string>> UpdateAsync(
        string voucherNo,
        SaleUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _saleService.UpdateAsync(voucherNo, request, cancellationToken);
        return "Sale updated.".ToInformationResponse("Sale updated.");
    }

    [HttpDelete("{voucherNo}")]
    [MustHavePermission(AppAction.Delete, AppResource.Sales)]
    [OpenApiOperation("Delete a sale voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteAsync(string voucherNo, CancellationToken cancellationToken)
    {
        await _saleService.DeleteAsync(voucherNo, cancellationToken);
        await _attachmentService.DeleteAllAttachmentsAsync(VType, voucherNo, cancellationToken);
        return "Sale deleted.".ToInformationResponse("Sale deleted.");
    }

    [HttpDelete("{voucherNo}/lines/{seq}")]
    [MustHavePermission(AppAction.Delete, AppResource.Sales)]
    [OpenApiOperation("Delete a single line from a sale voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteLineAsync(string voucherNo, int seq, CancellationToken cancellationToken)
    {
        await _saleService.DeleteLineAsync(voucherNo, seq, cancellationToken);
        return "Sale line deleted.".ToInformationResponse("Sale line deleted.");
    }

    [HttpPost("attachments/presigned-upload-url")]
    [MustHavePermission(new[] { AppAction.Create, AppAction.Update }, AppResource.Sales)]
    [OpenApiOperation("Generate pre-signed upload URL for sale attachment.", "")]
    public async Task<HttpResponseDto<PresignedUploadUrlResponse?>> GetAttachmentUploadUrlAsync(
        [FromQuery] string fileName,
        CancellationToken cancellationToken)
    {
        var response = await _attachmentService.GetUploadUrlAsync(VType, fileName, cancellationToken);
        return response.ToInformationResponse();
    }

    [HttpGet("{voucherNo}/attachments")]
    [MustHavePermission(AppAction.View, AppResource.Sales)]
    [OpenApiOperation("Get attachments for a sale voucher.", "")]
    public async Task<HttpResponseDto<List<VoucherAttachmentDto>>> GetAttachmentsAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _attachmentService.GetAttachmentsAsync(VType, voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost("{voucherNo}/attachments")]
    [MustHavePermission(new[] { AppAction.Create, AppAction.Update }, AppResource.Sales)]
    [OpenApiOperation("Attach a file to a sale voucher.", "")]
    public async Task<HttpResponseDto<VoucherAttachmentDto>> AddAttachmentAsync(
        string voucherNo,
        VoucherAttachmentCreateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _attachmentService.AddAttachmentAsync(VType, voucherNo, request.MediaId, request.FileName, request.Description, cancellationToken);
        return result.ToInformationResponse("Attachment added.");
    }

    [HttpDelete("{voucherNo}/attachments/{attachmentId:int}")]
    [MustHavePermission(new[] { AppAction.Update, AppAction.Delete }, AppResource.Sales)]
    [OpenApiOperation("Delete an attachment from a sale voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteAttachmentAsync(
        string voucherNo,
        int attachmentId,
        CancellationToken cancellationToken)
    {
        await _attachmentService.DeleteAttachmentAsync(VType, voucherNo, attachmentId, cancellationToken);
        return "Attachment deleted.".ToInformationResponse("Attachment deleted.");
    }
}
