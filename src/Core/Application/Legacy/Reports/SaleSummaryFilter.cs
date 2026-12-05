namespace Retailer.Application.Legacy.Reports;

public class SaleSummaryFilter
{
    public DateOnly FromDate { get; set; } = DateOnly.FromDateTime(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
    public DateOnly ToDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public string GroupBy { get; set; } = "day";
    public string? CustomerAccount { get; set; }
}
