using Retailer.Application.Common.Interfaces;
using Retailer.Application.Legacy.Payments;
using Retailer.Application.Legacy.VoucherAttachments;
using Retailer.Infrastructure.Common.Extensions;
using Retailer.Infrastructure.Auth.Permissions;
using Retailer.Shared.Authorization;

namespace Retailer.Host.Controllers.Legacy;

public class PaymentsController : VersionNeutralApiController
{
    private const string VType = "PV";
    private readonly IPaymentService _paymentService;
    private readonly IVoucherAttachmentService _attachmentService;

    public PaymentsController(IPaymentService paymentService, IVoucherAttachmentService attachmentService)
    {
        _paymentService = paymentService;
        _attachmentService = attachmentService;
    }

    [HttpGet]
    [MustHavePermission(AppAction.View, AppResource.PaymentVouchers)]
    [OpenApiOperation("Get payment voucher list (obsolete).", "Obsolete: returns the full unpaginated list. Use GET api/payments/paged instead. Will be removed.")]
    [Obsolete("Use GET api/payments/paged. This endpoint will be removed.")]
    public async Task<HttpResponseDto<List<PaymentResponse>>> GetListAsync(
        [FromQuery] PaymentListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("paged")]
    [MustHavePermission(AppAction.View, AppResource.PaymentVouchers)]
    [OpenApiOperation("Get payment voucher list (paginated).", "Server-side pagination. Supports pageNumber, pageSize, fromDate, toDate, cashBankAccount, account, narration, voucherNo.")]
    public async Task<HttpResponseDto<PaginationResponse<PaymentResponse>>> GetPagedListAsync(
        [FromQuery] PaymentPagedListFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetPagedListAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("accounts/{accountId}/balance")]
    [OpenApiOperation("Get current account balance for payment form.", "")]
    public async Task<HttpResponseDto<PaymentBalanceResponse>> GetAccountBalanceAsync(string accountId, CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetAccountBalanceAsync(accountId, cancellationToken);
        return new PaymentBalanceResponse { Balance = result }.ToInformationResponse();
    }

    [HttpGet("{voucherNo}")]
    [MustHavePermission(AppAction.View, AppResource.PaymentVouchers)]
    [OpenApiOperation("Get payment voucher detail.", "")]
    public async Task<HttpResponseDto<List<PaymentLineResponse>>> GetDetailAsync(
        string voucherNo,
        [FromQuery] string? cashBankAccount,
        CancellationToken cancellationToken)
    {
        var result = await _paymentService.GetDetailAsync(voucherNo, cashBankAccount, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost]
    [MustHavePermission(AppAction.Create, AppResource.PaymentVouchers)]
    [OpenApiOperation("Create a new payment voucher.", "")]
    public async Task<HttpResponseDto<string>> CreateAsync(
        PaymentCreateRequest request,
        CancellationToken cancellationToken)
    {
        var voucherNo = await _paymentService.CreateAsync(request, cancellationToken);
        return voucherNo.ToInformationResponse("Payment created.");
    }

    [HttpPut("{voucherNo}")]
    [MustHavePermission(AppAction.Update, AppResource.PaymentVouchers)]
    [OpenApiOperation("Update an existing payment voucher.", "")]
    public async Task<HttpResponseDto<string>> UpdateAsync(
        string voucherNo,
        PaymentUpdateRequest request,
        CancellationToken cancellationToken)
    {
        await _paymentService.UpdateAsync(voucherNo, request, cancellationToken);
        return "Payment updated.".ToInformationResponse("Payment updated.");
    }

    [HttpDelete("{voucherNo}")]
    [MustHavePermission(AppAction.Delete, AppResource.PaymentVouchers)]
    [OpenApiOperation("Delete a payment voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        await _paymentService.DeleteAsync(voucherNo, cancellationToken);
        await _attachmentService.DeleteAllAttachmentsAsync(VType, voucherNo, cancellationToken);
        return "Payment deleted.".ToInformationResponse("Payment deleted.");
    }

    [HttpDelete("{voucherNo}/lines/{seq}")]
    [MustHavePermission(AppAction.Delete, AppResource.PaymentVouchers)]
    [OpenApiOperation("Delete a single line from a payment voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteLineAsync(
        string voucherNo,
        int seq,
        CancellationToken cancellationToken)
    {
        await _paymentService.DeleteLineAsync(voucherNo, seq, cancellationToken);
        return "Payment line deleted.".ToInformationResponse("Payment line deleted.");
    }

    [HttpPost("attachments/presigned-upload-url")]
    [MustHavePermission(new[] { AppAction.Create, AppAction.Update }, AppResource.PaymentVouchers)]
    [OpenApiOperation("Generate pre-signed upload URL for payment voucher attachment.", "")]
    public async Task<HttpResponseDto<PresignedUploadUrlResponse?>> GetAttachmentUploadUrlAsync(
        [FromQuery] string fileName,
        CancellationToken cancellationToken)
    {
        var response = await _attachmentService.GetUploadUrlAsync(VType, fileName, cancellationToken);
        return response.ToInformationResponse();
    }

    [HttpGet("{voucherNo}/attachments")]
    [MustHavePermission(AppAction.View, AppResource.PaymentVouchers)]
    [OpenApiOperation("Get attachments for a payment voucher.", "")]
    public async Task<HttpResponseDto<List<VoucherAttachmentDto>>> GetAttachmentsAsync(
        string voucherNo,
        CancellationToken cancellationToken)
    {
        var result = await _attachmentService.GetAttachmentsAsync(VType, voucherNo, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpPost("{voucherNo}/attachments")]
    [MustHavePermission(new[] { AppAction.Create, AppAction.Update }, AppResource.PaymentVouchers)]
    [OpenApiOperation("Attach a file to a payment voucher.", "")]
    public async Task<HttpResponseDto<VoucherAttachmentDto>> AddAttachmentAsync(
        string voucherNo,
        VoucherAttachmentCreateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _attachmentService.AddAttachmentAsync(VType, voucherNo, request.MediaId, request.FileName, request.Description, cancellationToken);
        return result.ToInformationResponse("Attachment added.");
    }

    [HttpDelete("{voucherNo}/attachments/{attachmentId:int}")]
    [MustHavePermission(new[] { AppAction.Update, AppAction.Delete }, AppResource.PaymentVouchers)]
    [OpenApiOperation("Delete an attachment from a payment voucher.", "")]
    public async Task<HttpResponseDto<string>> DeleteAttachmentAsync(
        string voucherNo,
        int attachmentId,
        CancellationToken cancellationToken)
    {
        await _attachmentService.DeleteAttachmentAsync(VType, voucherNo, attachmentId, cancellationToken);
        return "Attachment deleted.".ToInformationResponse("Attachment deleted.");
    }
}
