using System.ComponentModel.DataAnnotations.Schema;
using Retailer.Domain.Common.Contracts;

namespace Retailer.Domain.Legacy;

[Table("VoucherAttachments")]
public class VoucherAttachment : AuditableEntity, IAggregateRoot
{
    public string VType { get; set; } = default!;
    public string VNo { get; set; } = default!;
    public string MediaId { get; set; } = default!;
    public string? FileName { get; set; }
    public string? Description { get; set; }
}
