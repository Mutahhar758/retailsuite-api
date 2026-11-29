namespace Retailer.Application.Legacy.VoucherAttachments;

public class VoucherAttachmentDto
{
    public int Id { get; set; }
    public string VType { get; set; } = default!;
    public string VNo { get; set; } = default!;
    public string MediaId { get; set; } = default!;
    public string FileName { get; set; } = default!;
    public string? FileUrl { get; set; }
    public string? DownloadUrl { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedOn { get; set; }
    public string? CreatedBy { get; set; }
}

public class VoucherAttachmentCreateRequest
{
    public string MediaId { get; set; } = default!;
    public string? FileName { get; set; }
    public string? Description { get; set; }
}
