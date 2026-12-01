using Retailer.Application.Common.Interfaces;
using Retailer.Application.Legacy.JournalVouchers;
using Retailer.Application.Legacy.VoucherAttachments;
using Retailer.Infrastructure.Common.Extensions;
using Retailer.Infrastructure.Auth.Permissions;
using Retailer.Shared.Authorization;

namespace Retailer.Host.Controllers.Legacy;

public class JournalVouchersController : VersionNeutralApiController
{
    private const string VType = "JV";
    private readonly IJournalVoucherService _journalVoucherService;
    private readonly IVoucherAttachmentService _attachmentService;

    public JournalVouchersController(IJournalVoucherService journalVoucherService, IVoucherAttachmentService attachmentService)
    {
        _journalVoucherService = journalVoucherService;
        _attachmentService = attachmentService;
    }

    [HttpGet]
    [MustHavePermission(AppAction.View, AppResource.JournalVouchers)]
    [OpenApiOperation("Get journal voucher list (obsolete).", "Obsolete: returns the full unpaginated list. Use GET api/journalvouchers/paged instead. Will be removed.")]
    [Obsolete("Use GET api/journalvouchers/paged. This endpoint will be removed.")]
    public async Task<HttpResponseDto<List<JournalVoucherResponse>>> GetListAsync(
        [FromQuery] JournalVoucherListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _journalVoucherService.GetListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("paged")]
    [MustHavePermission(AppAction.View, AppResource.JournalVouchers)]
    [OpenApiOperation("Get journal voucher list (paginated).", "Server-side pagination. Supports pageNumber, pageSize, fromDate, toDate, account, narration, voucherNo.")]
    public async Task<HttpResponseDto<PaginationResponse<JournalVoucherResponse>>> GetPagedListAsync(
        [FromQuery] JournalVoucherPagedListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _journalVoucherService.GetPagedListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("accounts/{accountId}/balance")]
    [OpenApiOperation("Get current account balance for journal voucher form.", "")]
    public async Task<HttpResponseDto<JournalVoucherBalanceResponse>> GetAccountBalanceAsync(string accountId, CancellationToken cancellationToken)
    {
        var result = await _journalVoucherService.GetAccountBalanceAsync(accountId, cancellationToken);
        return new JournalVoucherBalanceResponse { Balance = result }.ToInformationResponse();
    }

    [HttpGet("{voucherNo}")]
    [MustHavePermission(AppAction.View, AppResource.JournalVouchers)]
    [OpenApiOperation("Get journal voucher detail.", "")]
    public async Task<HttpResponseDto<List<JournalVoucherLineResponse>>> GetDetailAsync(
        string voucherNo,
        [FromQuery] string? account,
        CancellationToken cancellationToken)
    {
        var result = await _journalVoucherService.GetDetailAsync(voucherNo, account, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost]
    [MustHavePermission(AppAction.Create, AppResource.JournalVouchers)]
    [OpenApiOperation("Create a new journal voucher.", "")]
    public async Task<HttpResponseDto<string>> CreateAsync(
        JournalVoucherCreateRequest request,
        CancellationToken cancellationToken)
    {
        var voucherNo = await _journalVoucherService.CreateAsync(request, cancellationToken);
        return voucherNo.ToInformationResponse("Journal voucher created.");
    }

    [HttpPut("{voucherNo}")]
    [MustHavePermission(AppAction.Update, AppResource.JournalVouchers)]
    [OpenApiOperation("Update an existing journal voucher.", "")]
    public async Task<HttpResponseDto<string>> UpdateAsync(
        string voucherNo,
        JournalVoucherUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _journalVoucherService.UpdateAsync(voucherNo, request, cancellationToken);
        return "Journal voucher updated.".ToInformationResponse("Journal voucher updated.");
    }

    [HttpDelete("{voucherNo}")]
    [MustHavePermission(AppAction.Delete, AppResource.JournalVouchers)]
    [OpenApiOperation("Delete a journal voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        await _journalVoucherService.DeleteAsync(voucherNo, cancellationToken);
        await _attachmentService.DeleteAllAttachmentsAsync(VType, voucherNo, cancellationToken);
        return "Journal voucher deleted.".ToInformationResponse("Journal voucher deleted.");
    }

    [HttpDelete("{voucherNo}/lines/{seq}")]
    [MustHavePermission(AppAction.Delete, AppResource.JournalVouchers)]
    [OpenApiOperation("Delete a single line from a journal voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteLineAsync(
        string voucherNo,
        int seq,
        CancellationToken cancellationToken)
    {
        await _journalVoucherService.DeleteLineAsync(voucherNo, seq, cancellationToken);
        return "Journal voucher line deleted.".ToInformationResponse("Journal voucher line deleted.");
    }

    [HttpPost("attachments/presigned-upload-url")]
    [MustHavePermission(new[] { AppAction.Create, AppAction.Update }, AppResource.JournalVouchers)]
    [OpenApiOperation("Generate pre-signed upload URL for journal voucher attachment.", "")]
    public async Task<HttpResponseDto<PresignedUploadUrlResponse?>> GetAttachmentUploadUrlAsync(
        [FromQuery] string fileName,
        CancellationToken cancellationToken)
    {
        var response = await _attachmentService.GetUploadUrlAsync(VType, fileName, cancellationToken);
        return response.ToInformationResponse();
    }

    [HttpGet("{voucherNo}/attachments")]
    [MustHavePermission(AppAction.View, AppResource.JournalVouchers)]
    [OpenApiOperation("Get attachments for a journal voucher.", "")]
    public async Task<HttpResponseDto<List<VoucherAttachmentDto>>> GetAttachmentsAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _attachmentService.GetAttachmentsAsync(VType, voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost("{voucherNo}/attachments")]
    [MustHavePermission(new[] { AppAction.Create, AppAction.Update }, AppResource.JournalVouchers)]
    [OpenApiOperation("Attach a file to a journal voucher.", "")]
    public async Task<HttpResponseDto<VoucherAttachmentDto>> AddAttachmentAsync(
        string voucherNo,
        VoucherAttachmentCreateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _attachmentService.AddAttachmentAsync(VType, voucherNo, request.MediaId, request.FileName, request.Description, cancellationToken);
        return result.ToInformationResponse("Attachment added.");
    }

    [HttpDelete("{voucherNo}/attachments/{attachmentId:int}")]
    [MustHavePermission(new[] { AppAction.Update, AppAction.Delete }, AppResource.JournalVouchers)]
    [OpenApiOperation("Delete an attachment from a journal voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteAttachmentAsync(
        string voucherNo,
        int attachmentId,
        CancellationToken cancellationToken)
    {
        await _attachmentService.DeleteAttachmentAsync(VType, voucherNo, attachmentId, cancellationToken);
        return "Attachment deleted.".ToInformationResponse("Attachment deleted.");
    }
}
