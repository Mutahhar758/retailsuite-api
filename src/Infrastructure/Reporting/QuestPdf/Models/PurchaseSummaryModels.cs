namespace Retailer.Infrastructure.Reporting.QuestPdf.Models;

public class PurchaseSummaryReportItem
{
    public string PeriodKey { get; set; } = default!;
    public string PeriodLabel { get; set; } = default!;
    public DateOnly PeriodDate { get; set; }
    public int InvoiceCount { get; set; }
    public int ReturnCount { get; set; }
    public decimal PurchaseQty { get; set; }
    public decimal ReturnQty { get; set; }
    public decimal NetQty => PurchaseQty - ReturnQty;
    public decimal GrossPurchases { get; set; }
    public decimal Discount { get; set; }
    public decimal ReturnAmount { get; set; }
    public decimal NetPurchases { get; set; }
    public decimal CashPaid { get; set; }
    public decimal CreditBalance => NetPurchases - CashPaid;
}

public class PurchaseSummaryReportHeader
{
    public string CompanyName { get; set; } = "RETAIL SUITE";
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string GroupBy { get; set; } = "day";
    public string? VendorFilter { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.Now;

    public int TotalInvoices { get; set; }
    public int TotalReturnInvoices { get; set; }
    public decimal TotalQty { get; set; }
    public decimal TotalReturnQty { get; set; }
    public decimal NetQty => TotalQty - TotalReturnQty;
    public decimal TotalGrossPurchases { get; set; }
    public decimal TotalDiscount { get; set; }
    public decimal TotalReturnAmount { get; set; }
    public decimal TotalNetPurchases { get; set; }
    public decimal TotalCashPaid { get; set; }
    public decimal TotalCreditBalance => TotalNetPurchases - TotalCashPaid;
    public int PeriodCount { get; set; }
}
