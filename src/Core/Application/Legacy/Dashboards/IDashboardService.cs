using Retailer.Application.Common.Interfaces;

namespace Retailer.Application.Legacy.Dashboards;

public interface IDashboardService : ITransientService
{
    Task<DashboardStatsDto> GetStatsAsync(DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken);
    Task<List<SalesTrendDto>> GetSalesTrendAsync(DateOnly? fromDate, DateOnly? toDate, string? granularity, CancellationToken cancellationToken);
    Task<List<CashFlowTrendDto>> GetCashFlowTrendAsync(DateOnly? fromDate, DateOnly? toDate, string? granularity, CancellationToken cancellationToken);
    Task<List<ExpenseCategoryDto>> GetExpensesByCategoryAsync(DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken);
    Task<List<RecentExpenseDto>> GetRecentExpensesAsync(DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken);
    Task<List<StockStatusDto>> GetStockStatusAsync(DateOnly? toDate, CancellationToken cancellationToken);
    Task<List<RecentPaymentDto>> GetRecentPaymentsAsync(DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken);
}

public class DashboardStatsDto
{
    public decimal TotalSalesMTD { get; set; }
    public decimal CashInMTD { get; set; }
    public decimal CashOutMTD { get; set; }
    public decimal TotalStockValue { get; set; }
}
