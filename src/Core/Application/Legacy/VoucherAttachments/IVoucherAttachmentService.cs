using Retailer.Application.Common.Interfaces;

namespace Retailer.Application.Legacy.VoucherAttachments;

public interface IVoucherAttachmentService : ITransientService
{
    Task<PresignedUploadUrlResponse?> GetUploadUrlAsync(string vType, string fileName, CancellationToken cancellationToken);
    Task<List<VoucherAttachmentDto>> GetAttachmentsAsync(string vType, string voucherNo, CancellationToken cancellationToken);
    Task<VoucherAttachmentDto> AddAttachmentAsync(string vType, string voucherNo, string mediaId, string? fileName, string? description, CancellationToken cancellationToken);
    Task DeleteAttachmentAsync(string vType, string voucherNo, int attachmentId, CancellationToken cancellationToken);
    Task DeleteAllAttachmentsAsync(string vType, string voucherNo, CancellationToken cancellationToken);
}
