using Microsoft.EntityFrameworkCore;
using Retailer.Application.Common.Exceptions;
using Retailer.Application.Common.Interfaces;
using Retailer.Application.Common.Persistence;
using Retailer.Application.Legacy.VoucherAttachments;
using Retailer.Domain.Legacy;

namespace Retailer.Infrastructure.Legacy.VoucherAttachments;

public class VoucherAttachmentService : IVoucherAttachmentService
{
    private const int MaxAttachmentsPerVoucher = 2;

    private static readonly Dictionary<string, string> SubFolderByVType = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SL"] = "sales",
        ["PU"] = "purchases",
        ["PV"] = "payments",
        ["RV"] = "receipts",
        ["JV"] = "journals",
    };

    private readonly IRepository<VoucherAttachment> _attachmentRepository;
    private readonly IMediaServiceClient _mediaServiceClient;

    public VoucherAttachmentService(
        IRepository<VoucherAttachment> attachmentRepository,
        IMediaServiceClient mediaServiceClient)
    {
        _attachmentRepository = attachmentRepository;
        _mediaServiceClient = mediaServiceClient;
    }

    private static string NormalizeVType(string vType)
    {
        if (string.IsNullOrWhiteSpace(vType) || !SubFolderByVType.ContainsKey(vType.Trim()))
            throw new BadRequestException($"Unsupported voucher type '{vType}'.");

        return vType.Trim().ToUpperInvariant();
    }

    public async Task<PresignedUploadUrlResponse?> GetUploadUrlAsync(string vType, string fileName, CancellationToken cancellationToken)
    {
        var normalizedType = NormalizeVType(vType);

        if (string.IsNullOrWhiteSpace(fileName))
            throw new BadRequestException("File name is required.");

        var cleanFileName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(cleanFileName) || cleanFileName != fileName || fileName.Contains("..") || fileName.Contains('/') || fileName.Contains('\\'))
        {
            throw new BadRequestException("Invalid file name. Only plain file names without paths are allowed.");
        }

        var subFolder = SubFolderByVType[normalizedType];
        var response = await _mediaServiceClient.GetUploadUrlAsync(cleanFileName, subFolder, cancellationToken);
        return response ?? throw new InternalServerException("Failed to generate upload URL for voucher attachment.");
    }

    public async Task<List<VoucherAttachmentDto>> GetAttachmentsAsync(string vType, string voucherNo, CancellationToken cancellationToken)
    {
        var normalizedType = NormalizeVType(vType);

        var attachments = await _attachmentRepository.GetAll().AsNoTracking()
            .Where(a => a.VType == normalizedType && a.VNo == voucherNo)
            .OrderBy(a => a.CreatedOn)
            .ToListAsync(cancellationToken);

        var dtos = attachments.Select(a => new VoucherAttachmentDto
        {
            Id = a.Id,
            VType = a.VType,
            VNo = a.VNo,
            MediaId = a.MediaId,
            FileName = a.FileName ?? "Attachment",
            Description = a.Description,
            CreatedOn = a.CreatedOn,
            CreatedBy = a.CreatedBy
        }).ToList();

        var tasks = dtos
            .Where(x => !string.IsNullOrEmpty(x.MediaId))
            .Select(async item =>
            {
                try
                {
                    var sasResponse = await _mediaServiceClient.GetViewTokenAsync(item.MediaId, 24, cancellationToken);
                    if (sasResponse != null)
                    {
                        item.FileUrl = sasResponse.ViewUrl;
                        item.DownloadUrl = sasResponse.DownloadUrl ?? sasResponse.ViewUrl;
                    }
                }
                catch
                {
                    // Fail-safe: return metadata even if media storage is temporarily unreachable
                }
            });

        await Task.WhenAll(tasks);
        return dtos;
    }

    public async Task<VoucherAttachmentDto> AddAttachmentAsync(
        string vType,
        string voucherNo,
        string mediaId,
        string? fileName,
        string? description,
        CancellationToken cancellationToken)
    {
        var normalizedType = NormalizeVType(vType);

        if (string.IsNullOrWhiteSpace(voucherNo))
            throw new BadRequestException("Voucher number is required.");

        if (string.IsNullOrWhiteSpace(mediaId))
            throw new BadRequestException("Media ID is required.");

        var existingCount = await _attachmentRepository.GetAll().AsNoTracking()
            .CountAsync(a => a.VType == normalizedType && a.VNo == voucherNo, cancellationToken);

        if (existingCount >= MaxAttachmentsPerVoucher)
            throw new BadRequestException($"Maximum {MaxAttachmentsPerVoucher} attachments are allowed per voucher.");

        var attachment = new VoucherAttachment
        {
            VType = normalizedType,
            VNo = voucherNo,
            MediaId = mediaId,
            FileName = string.IsNullOrWhiteSpace(fileName) ? "Attachment" : Path.GetFileName(fileName),
            Description = description
        };

        await _attachmentRepository.AddAsync(attachment, true);

        var dto = new VoucherAttachmentDto
        {
            Id = attachment.Id,
            VType = attachment.VType,
            VNo = attachment.VNo,
            MediaId = attachment.MediaId,
            FileName = attachment.FileName,
            Description = attachment.Description,
            CreatedOn = attachment.CreatedOn,
            CreatedBy = attachment.CreatedBy
        };

        try
        {
            var sasResponse = await _mediaServiceClient.GetViewTokenAsync(attachment.MediaId, 24, cancellationToken);
            if (sasResponse != null)
            {
                dto.FileUrl = sasResponse.ViewUrl;
                dto.DownloadUrl = sasResponse.DownloadUrl ?? sasResponse.ViewUrl;
            }
        }
        catch
        {
            // Fail-safe
        }

        return dto;
    }

    public async Task DeleteAttachmentAsync(string vType, string voucherNo, int attachmentId, CancellationToken cancellationToken)
    {
        var normalizedType = NormalizeVType(vType);

        var attachment = await _attachmentRepository.GetAll()
            .FirstOrDefaultAsync(x => x.VType == normalizedType && x.VNo == voucherNo && x.Id == attachmentId, cancellationToken);

        if (attachment != null)
        {
            await _attachmentRepository.DeleteAsync(attachment, true);
        }
    }

    public async Task DeleteAllAttachmentsAsync(string vType, string voucherNo, CancellationToken cancellationToken)
    {
        var normalizedType = NormalizeVType(vType);

        var attachments = await _attachmentRepository.GetAll()
            .Where(x => x.VType == normalizedType && x.VNo == voucherNo)
            .ToListAsync(cancellationToken);

        if (attachments.Count > 0)
        {
            foreach (var attachment in attachments)
            {
                await _attachmentRepository.DeleteAsync(attachment, false);
            }
            await _attachmentRepository.SaveChangesAsync(cancellationToken);
        }
    }
}
