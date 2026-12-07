using Retailer.Application.Legacy.Dashboards;
using Retailer.Infrastructure.Common.Extensions;
using Retailer.Infrastructure.Auth.Permissions;
using Retailer.Shared.Authorization;

namespace Retailer.Host.Controllers.Legacy;

public class DashboardsController : VersionNeutralApiController
{
    private readonly IDashboardService _dashboardService;

    public DashboardsController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("stats")]
    [MustHavePermission(AppAction.View, AppResource.Dashboard)]
    [OpenApiOperation("Get dashboard summary statistics.", "")]
    public async Task<HttpResponseDto<DashboardStatsDto>> GetStatsAsync(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var result = await _dashboardService.GetStatsAsync(fromDate, toDate, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("sales-trend")]
    [MustHavePermission(AppAction.View, AppResource.Dashboard)]
    [OpenApiOperation("Get sales trend data (daily or monthly).", "")]
    public async Task<HttpResponseDto<List<SalesTrendDto>>> GetSalesTrendAsync(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] string? granularity,
        CancellationToken cancellationToken)
    {
        var result = await _dashboardService.GetSalesTrendAsync(fromDate, toDate, granularity, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("cash-flow-trend")]
    [MustHavePermission(AppAction.View, AppResource.Dashboard)]
    [OpenApiOperation("Get combined cash and bank flow trend data (In vs Out, daily or monthly).", "")]
    public async Task<HttpResponseDto<List<CashFlowTrendDto>>> GetCashFlowTrendAsync(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] string? granularity,
        CancellationToken cancellationToken)
    {
        var result = await _dashboardService.GetCashFlowTrendAsync(fromDate, toDate, granularity, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("expenses-by-category")]
    [MustHavePermission(AppAction.View, AppResource.Dashboard)]
    [OpenApiOperation("Get breakdown of expenses by category for the selected period.", "")]
    public async Task<HttpResponseDto<List<ExpenseCategoryDto>>> GetExpensesByCategoryAsync(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var result = await _dashboardService.GetExpensesByCategoryAsync(fromDate, toDate, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("recent-expenses")]
    [MustHavePermission(AppAction.View, AppResource.Dashboard)]
    [OpenApiOperation("Get the most recent expense entries.", "")]
    public async Task<HttpResponseDto<List<RecentExpenseDto>>> GetRecentExpensesAsync(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var result = await _dashboardService.GetRecentExpensesAsync(fromDate, toDate, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("stock-status")]
    [MustHavePermission(AppAction.View, AppResource.Dashboard)]
    [OpenApiOperation("Get top stock items by value and their status.", "")]
    public async Task<HttpResponseDto<List<StockStatusDto>>> GetStockStatusAsync(
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var result = await _dashboardService.GetStockStatusAsync(toDate, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("recent-payments")]
    [MustHavePermission(AppAction.View, AppResource.Dashboard)]
    [OpenApiOperation("Get the most recent cash and bank receipt and payment transactions.", "")]
    public async Task<HttpResponseDto<List<RecentPaymentDto>>> GetRecentPaymentsAsync(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var result = await _dashboardService.GetRecentPaymentsAsync(fromDate, toDate, cancellationToken);
        return result.ToInformationResponse();
    }
}
