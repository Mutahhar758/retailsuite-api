using Retailer.Application.Common.Interfaces;
using Retailer.Application.Legacy.Receipts;
using Retailer.Application.Legacy.VoucherAttachments;
using Retailer.Infrastructure.Common.Extensions;
using Retailer.Infrastructure.Auth.Permissions;
using Retailer.Shared.Authorization;

namespace Retailer.Host.Controllers.Legacy;

public class ReceiptsController : VersionNeutralApiController
{
    private const string VType = "RV";
    private readonly IReceiptService _receiptService;
    private readonly IVoucherAttachmentService _attachmentService;

    public ReceiptsController(IReceiptService receiptService, IVoucherAttachmentService attachmentService)
    {
        _receiptService = receiptService;
        _attachmentService = attachmentService;
    }

    [HttpGet]
    [MustHavePermission(AppAction.View, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Get receipt voucher list (obsolete).", "Obsolete: returns the full unpaginated list. Use GET api/receipts/paged instead. Will be removed.")]
    [Obsolete("Use GET api/receipts/paged. This endpoint will be removed.")]
    public async Task<HttpResponseDto<List<ReceiptResponse>>> GetListAsync(
        [FromQuery] ReceiptListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _receiptService.GetListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("paged")]
    [MustHavePermission(AppAction.View, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Get receipt voucher list (paginated).", "Server-side pagination. Supports pageNumber, pageSize, fromDate, toDate, cashBankAccount, account, narration, voucherNo.")]
    public async Task<HttpResponseDto<PaginationResponse<ReceiptResponse>>> GetPagedListAsync(
        [FromQuery] ReceiptPagedListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _receiptService.GetPagedListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("accounts/{accountId}/balance")]
    [OpenApiOperation("Get current account balance for receipt form.", "")]
    public async Task<HttpResponseDto<ReceiptBalanceResponse>> GetAccountBalanceAsync(string accountId, CancellationToken cancellationToken)
    {
        var result = await _receiptService.GetAccountBalanceAsync(accountId, cancellationToken);
        return new ReceiptBalanceResponse { Balance = result }.ToInformationResponse();
    }

    [HttpGet("{voucherNo}")]
    [MustHavePermission(AppAction.View, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Get receipt voucher detail.", "")]
    public async Task<HttpResponseDto<List<ReceiptLineResponse>>> GetDetailAsync(
        string voucherNo,
        [FromQuery] string? cashBankAccount,
        CancellationToken cancellationToken)
    {
        var result = await _receiptService.GetDetailAsync(voucherNo, cashBankAccount, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost]
    [MustHavePermission(AppAction.Create, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Create a new receipt voucher.", "")]
    public async Task<HttpResponseDto<string>> CreateAsync(
        ReceiptCreateRequest request,
        CancellationToken cancellationToken)
    {
        var voucherNo = await _receiptService.CreateAsync(request, cancellationToken);
        return voucherNo.ToInformationResponse("Receipt created.");
    }

    [HttpPut("{voucherNo}")]
    [MustHavePermission(AppAction.Update, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Update an existing receipt voucher.", "")]
    public async Task<HttpResponseDto<string>> UpdateAsync(
        string voucherNo,
        ReceiptUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _receiptService.UpdateAsync(voucherNo, request, cancellationToken);
        return "Receipt updated.".ToInformationResponse("Receipt updated.");
    }

    [HttpDelete("{voucherNo}")]
    [MustHavePermission(AppAction.Delete, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Delete a receipt voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        await _receiptService.DeleteAsync(voucherNo, cancellationToken);
        await _attachmentService.DeleteAllAttachmentsAsync(VType, voucherNo, cancellationToken);
        return "Receipt deleted.".ToInformationResponse("Receipt deleted.");
    }

    [HttpDelete("{voucherNo}/lines/{seq}")]
    [MustHavePermission(AppAction.Delete, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Delete a single line from a receipt voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteLineAsync(
        string voucherNo,
        int seq,
        CancellationToken cancellationToken)
    {
        await _receiptService.DeleteLineAsync(voucherNo, seq, cancellationToken);
        return "Receipt line deleted.".ToInformationResponse("Receipt line deleted.");
    }

    [HttpPost("attachments/presigned-upload-url")]
    [MustHavePermission(new[] { AppAction.Create, AppAction.Update }, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Generate pre-signed upload URL for receipt voucher attachment.", "")]
    public async Task<HttpResponseDto<PresignedUploadUrlResponse?>> GetAttachmentUploadUrlAsync(
        [FromQuery] string fileName,
        CancellationToken cancellationToken)
    {
        var response = await _attachmentService.GetUploadUrlAsync(VType, fileName, cancellationToken);
        return response.ToInformationResponse();
    }

    [HttpGet("{voucherNo}/attachments")]
    [MustHavePermission(AppAction.View, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Get attachments for a receipt voucher.", "")]
    public async Task<HttpResponseDto<List<VoucherAttachmentDto>>> GetAttachmentsAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _attachmentService.GetAttachmentsAsync(VType, voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost("{voucherNo}/attachments")]
    [MustHavePermission(new[] { AppAction.Create, AppAction.Update }, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Attach a file to a receipt voucher.", "")]
    public async Task<HttpResponseDto<VoucherAttachmentDto>> AddAttachmentAsync(
        string voucherNo,
        VoucherAttachmentCreateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _attachmentService.AddAttachmentAsync(VType, voucherNo, request.MediaId, request.FileName, request.Description, cancellationToken);
        return result.ToInformationResponse("Attachment added.");
    }

    [HttpDelete("{voucherNo}/attachments/{attachmentId:int}")]
    [MustHavePermission(new[] { AppAction.Update, AppAction.Delete }, AppResource.ReceiptVouchers)]
    [OpenApiOperation("Delete an attachment from a receipt voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteAttachmentAsync(
        string voucherNo,
        int attachmentId,
        CancellationToken cancellationToken)
    {
        await _attachmentService.DeleteAttachmentAsync(VType, voucherNo, attachmentId, cancellationToken);
        return "Attachment deleted.".ToInformationResponse("Attachment deleted.");
    }
}
