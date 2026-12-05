namespace Retailer.Application.Legacy.Reports;

public class SaleSummaryResponse
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }
    public string GroupBy { get; set; } = "day";
    public int TotalInvoices { get; set; }
    public int TotalReturnInvoices { get; set; }
    public decimal TotalQty { get; set; }
    public decimal TotalReturnQty { get; set; }
    public decimal NetQty => TotalQty - TotalReturnQty;
    public decimal TotalGrossSales { get; set; }
    public decimal TotalDiscount { get; set; }
    public decimal TotalReturnAmount { get; set; }
    public decimal TotalNetSales { get; set; }
    public decimal TotalCashReceived { get; set; }
    public decimal TotalCreditBalance => TotalNetSales - TotalCashReceived;
    public int PeriodCount => Lines.Count;
    public List<SaleSummaryLineResponse> Lines { get; set; } = [];
}

public class SaleSummaryLineResponse
{
    public string PeriodKey { get; set; } = default!;
    public string PeriodLabel { get; set; } = default!;
    public DateOnly PeriodDate { get; set; }
    public int InvoiceCount { get; set; }
    public int ReturnCount { get; set; }
    public decimal SalesQty { get; set; }
    public decimal ReturnQty { get; set; }
    public decimal NetQty => SalesQty - ReturnQty;
    public decimal GrossSales { get; set; }
    public decimal Discount { get; set; }
    public decimal ReturnAmount { get; set; }
    public decimal NetSales { get; set; }
    public decimal CashReceived { get; set; }
    public decimal CreditBalance => NetSales - CashReceived;
}
