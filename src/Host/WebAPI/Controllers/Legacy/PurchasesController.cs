using Retailer.Application.Common.Interfaces;
using Retailer.Application.Legacy.Common;
using Retailer.Application.Legacy.Purchases;
using Retailer.Application.Legacy.VoucherAttachments;
using Retailer.Infrastructure.Common.Extensions;
using Retailer.Infrastructure.Auth.Permissions;
using Retailer.Shared.Authorization;

namespace Retailer.Host.Controllers.Legacy;

public class PurchasesController : VersionNeutralApiController
{
    private const string VType = "PU";
    private readonly IPurchaseService _purchaseService;
    private readonly IVoucherAttachmentService _attachmentService;

    public PurchasesController(IPurchaseService purchaseService, IVoucherAttachmentService attachmentService)
    {
        _purchaseService = purchaseService;
        _attachmentService = attachmentService;
    }

    [HttpGet]
    [Obsolete("Unpaginated list endpoint. Use /paged instead; this will be removed.")]
    [MustHavePermission(AppAction.View, AppResource.Purchases)]
    [OpenApiOperation("Get purchase voucher list.", "")]
    public async Task<HttpResponseDto<List<PurchaseResponse>>> GetListAsync(
        [FromQuery] PurchaseListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseService.GetListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("paged")]
    [MustHavePermission(AppAction.View, AppResource.Purchases)]
    [OpenApiOperation("Get purchase voucher list (paginated).", "Server-side pagination. Supports pageNumber, pageSize, fromDate, toDate, account, voucherNo.")]
    public async Task<HttpResponseDto<PaginationResponse<PurchaseResponse>>> GetPagedListAsync(
        [FromQuery] PurchasePagedListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseService.GetPagedListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("{voucherNo}")]
    [MustHavePermission(AppAction.View, AppResource.Purchases)]
    [OpenApiOperation("Get purchase voucher detail.", "")]
    public async Task<HttpResponseDto<List<PurchaseLineResponse>>> GetDetailAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseService.GetDetailAsync(voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("{voucherNo}/payments")]
    [MustHavePermission(AppAction.View, AppResource.Purchases)]
    [OpenApiOperation("Get payment entries for a purchase voucher.", "")]
    public async Task<HttpResponseDto<List<PaymentRecordResponse>>> GetPaymentsAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseService.GetPaymentsAsync(voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost]
    [MustHavePermission(AppAction.Create, AppResource.Purchases)]
    [OpenApiOperation("Create a new purchase voucher.", "")]
    public async Task<HttpResponseDto<string>> CreateAsync(PurchaseCreateRequest request, CancellationToken cancellationToken)
    {
        var voucherNo = await _purchaseService.CreateAsync(request, cancellationToken);
        return voucherNo.ToInformationResponse("Purchase created.");
    }

    [HttpPut("{voucherNo}")]
    [MustHavePermission(AppAction.Update, AppResource.Purchases)]
    [OpenApiOperation("Update an existing purchase voucher.", "")]
    public async Task<HttpResponseDto<string>> UpdateAsync(
        string voucherNo,
        PurchaseUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _purchaseService.UpdateAsync(voucherNo, request, cancellationToken);
        return "Purchase updated.".ToInformationResponse("Purchase updated.");
    }

    [HttpDelete("{voucherNo}")]
    [MustHavePermission(AppAction.Delete, AppResource.Purchases)]
    [OpenApiOperation("Delete a purchase voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteAsync(string voucherNo, CancellationToken cancellationToken)
    {
        await _purchaseService.DeleteAsync(voucherNo, cancellationToken);
        await _attachmentService.DeleteAllAttachmentsAsync(VType, voucherNo, cancellationToken);
        return "Purchase deleted.".ToInformationResponse("Purchase deleted.");
    }

    [HttpDelete("{voucherNo}/lines/{seq}")]
    [MustHavePermission(AppAction.Delete, AppResource.Purchases)]
    [OpenApiOperation("Delete a single line from a purchase voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteLineAsync(string voucherNo, int seq, CancellationToken cancellationToken)
    {
        await _purchaseService.DeleteLineAsync(voucherNo, seq, cancellationToken);
        return "Purchase line deleted.".ToInformationResponse("Purchase line deleted.");
    }

    [HttpPost("attachments/presigned-upload-url")]
    [MustHavePermission(new[] { AppAction.Create, AppAction.Update }, AppResource.Purchases)]
    [OpenApiOperation("Generate pre-signed upload URL for purchase attachment.", "")]
    public async Task<HttpResponseDto<PresignedUploadUrlResponse?>> GetAttachmentUploadUrlAsync(
        [FromQuery] string fileName,
        CancellationToken cancellationToken)
    {
        var response = await _attachmentService.GetUploadUrlAsync(VType, fileName, cancellationToken);
        return response.ToInformationResponse();
    }

    [HttpGet("{voucherNo}/attachments")]
    [MustHavePermission(AppAction.View, AppResource.Purchases)]
    [OpenApiOperation("Get attachments for a purchase voucher.", "")]
    public async Task<HttpResponseDto<List<VoucherAttachmentDto>>> GetAttachmentsAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _attachmentService.GetAttachmentsAsync(VType, voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost("{voucherNo}/attachments")]
    [MustHavePermission(new[] { AppAction.Create, AppAction.Update }, AppResource.Purchases)]
    [OpenApiOperation("Attach a file to a purchase voucher.", "")]
    public async Task<HttpResponseDto<VoucherAttachmentDto>> AddAttachmentAsync(
        string voucherNo,
        VoucherAttachmentCreateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _attachmentService.AddAttachmentAsync(VType, voucherNo, request.MediaId, request.FileName, request.Description, cancellationToken);
        return result.ToInformationResponse("Attachment added.");
    }

    [HttpDelete("{voucherNo}/attachments/{attachmentId:int}")]
    [MustHavePermission(new[] { AppAction.Update, AppAction.Delete }, AppResource.Purchases)]
    [OpenApiOperation("Delete an attachment from a purchase voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteAttachmentAsync(
        string voucherNo,
        int attachmentId,
        CancellationToken cancellationToken)
    {
        await _attachmentService.DeleteAttachmentAsync(VType, voucherNo, attachmentId, cancellationToken);
        return "Attachment deleted.".ToInformationResponse("Attachment deleted.");
    }
}
