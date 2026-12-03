using System.ComponentModel.DataAnnotations.Schema;

namespace Retailer.Domain.Legacy;

[Table("JobOrderExpense")]
public class JobOrderExpense : AuditableEntity, IAggregateRoot
{
    public int JobOrderId { get; set; }
    public int Seq { get; set; }
    public string Title { get; set; } = default!;
    public string? ExpenseAccountId { get; set; }
    public decimal Amount { get; set; }
    public string? VoucherNo { get; set; }
    public string? Remarks { get; set; }

    public JobOrder? JobOrder { get; set; }
    public ChartOfAccount? ExpenseAccount { get; set; }
}
