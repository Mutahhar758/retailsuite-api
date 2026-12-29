using Retailer.Application.Legacy.Reports;
using Retailer.Infrastructure.Common.Extensions;
using Retailer.Infrastructure.Auth.Permissions;
using Retailer.Shared.Authorization;

namespace Retailer.Host.Controllers.Legacy;

public class ReportsController : VersionNeutralApiController
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("account-statement")]
    [MustHavePermission(AppAction.View, AppResource.AccountStatement)]
    [OpenApiOperation("Get account statement report data.", "")]
    public async Task<HttpResponseDto<List<AccountStatementLineResponse>>> GetAccountStatementAsync(
        [FromQuery] AccountStatementFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetAccountStatementAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("account-statement/pdf")]
    [MustHavePermission(AppAction.View, AppResource.AccountStatement)]
    [OpenApiOperation("Get account statement report as a vector PDF document.", "")]
    public async Task<IActionResult> GetAccountStatementPdfAsync(
        [FromQuery] AccountStatementFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetAccountStatementPdfAsync(filter, cancellationToken);
        string fileName = $"AccountStatement_{filter.Account}_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("account-statement-with-due")]
    [MustHavePermission(AppAction.View, AppResource.AccountStatementWithDue)]
    [OpenApiOperation("Get account statement with due days report data.", "")]
    public async Task<HttpResponseDto<List<AccountStatementWithDueLineResponse>>> GetAccountStatementWithDueAsync(
        [FromQuery] AccountStatementFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetAccountStatementWithDueAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("account-statement-with-due/pdf")]
    [MustHavePermission(AppAction.View, AppResource.AccountStatementWithDue)]
    [OpenApiOperation("Get account statement with due days report as a vector PDF document.", "")]
    public async Task<IActionResult> GetAccountStatementWithDuePdfAsync(
        [FromQuery] AccountStatementFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetAccountStatementWithDuePdfAsync(filter, cancellationToken);
        string fileName = $"AccountStatementWithDue_{filter.Account}_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("balance-detail")]
    [MustHavePermission(AppAction.View, AppResource.AccountBalance)]
    [OpenApiOperation("Get balance detail report data.", "")]
    public async Task<HttpResponseDto<List<BalanceDetailLineResponse>>> GetBalanceDetailAsync(
        [FromQuery] BalanceDetailFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetBalanceDetailAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("balance-detail/pdf")]
    [MustHavePermission(AppAction.View, AppResource.AccountBalance)]
    [OpenApiOperation("Get balance detail report as a vector PDF document.", "")]
    public async Task<IActionResult> GetBalanceDetailPdfAsync(
        [FromQuery] BalanceDetailFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetBalanceDetailPdfAsync(filter, cancellationToken);
        string fileName = $"AccountBalance_{filter.Account}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("trial-balance")]
    [MustHavePermission(AppAction.View, AppResource.TrialBalance)]
    [OpenApiOperation("Get trial balance report data.", "")]
    public async Task<HttpResponseDto<List<TrialBalanceLineResponse>>> GetTrialBalanceAsync(
        [FromQuery] TrialBalanceFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetTrialBalanceAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("trial-balance/pdf")]
    [MustHavePermission(AppAction.View, AppResource.TrialBalance)]
    [OpenApiOperation("Get trial balance report as a vector PDF document.", "")]
    public async Task<IActionResult> GetTrialBalancePdfAsync(
        [FromQuery] TrialBalanceFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetTrialBalancePdfAsync(filter, cancellationToken);
        string fileName = $"TrialBalance_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("stock-ledger")]
    [MustHavePermission(AppAction.View, AppResource.StockLedger)]
    [OpenApiOperation("Get stock ledger report data.", "")]
    public async Task<HttpResponseDto<List<StockLedgerLineResponse>>> GetStockLedgerAsync(
        [FromQuery] StockLedgerFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetStockLedgerAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("stock-ledger/pdf")]
    [MustHavePermission(AppAction.View, AppResource.StockLedger)]
    [OpenApiOperation("Get stock ledger report as a vector PDF document.", "")]
    public async Task<IActionResult> GetStockLedgerPdfAsync(
        [FromQuery] StockLedgerFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetStockLedgerPdfAsync(filter, cancellationToken);
        string fileName = $"StockLedger_{filter.FkItem}_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("stock-balance")]
    [MustHavePermission(AppAction.View, AppResource.StockBalance)]
    [OpenApiOperation("Get stock balance report data.", "")]
    public async Task<HttpResponseDto<List<StockBalanceLineResponse>>> GetStockBalanceAsync(
        [FromQuery(Name = "")] StockBalanceFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetStockBalanceAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("stock-balance/pdf")]
    [MustHavePermission(AppAction.View, AppResource.StockBalance)]
    [OpenApiOperation("Get stock balance report as a vector PDF document.", "")]
    public async Task<IActionResult> GetStockBalancePdfAsync(
        [FromQuery(Name = "")] StockBalanceFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetStockBalancePdfAsync(filter, cancellationToken);
        string fileName = $"StockBalance_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("balance-sheet")]
    [MustHavePermission(AppAction.View, AppResource.BalanceSheet)]
    [OpenApiOperation("Get balance sheet report data.", "")]
    public async Task<HttpResponseDto<List<BalanceSheetLineResponse>>> GetBalanceSheetAsync(
        [FromQuery] BalanceSheetFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetBalanceSheetAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("balance-sheet/pdf")]
    [MustHavePermission(AppAction.View, AppResource.BalanceSheet)]
    [OpenApiOperation("Get balance sheet report as a vector PDF document.", "")]
    public async Task<IActionResult> GetBalanceSheetPdfAsync(
        [FromQuery] BalanceSheetFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetBalanceSheetPdfAsync(filter, cancellationToken);
        string fileName = $"BalanceSheet_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("income-summary")]
    [MustHavePermission(AppAction.View, AppResource.IncomeSummary)]
    [OpenApiOperation("Get income summary report data.", "")]
    public async Task<HttpResponseDto<List<IncomeSummaryLineResponse>>> GetIncomeSummaryAsync(
        [FromQuery] IncomeSummaryFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetIncomeSummaryAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("income-summary/pdf")]
    [MustHavePermission(AppAction.View, AppResource.IncomeSummary)]
    [OpenApiOperation("Get income summary report as a vector PDF document.", "")]
    public async Task<IActionResult> GetIncomeSummaryPdfAsync(
        [FromQuery] IncomeSummaryFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetIncomeSummaryPdfAsync(filter, cancellationToken);
        string fileName = $"IncomeSummary_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("profit-by-customer")]
    [MustHavePermission(AppAction.View, AppResource.ProfitByCustomer)]
    [OpenApiOperation("Get profit by customer report data (FIFO costing).", "")]
    public async Task<HttpResponseDto<ProfitByCustomerResponse>> GetProfitByCustomerAsync(
        [FromQuery] ProfitByCustomerFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetProfitByCustomerAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("profit-by-customer/pdf")]
    [MustHavePermission(AppAction.View, AppResource.ProfitByCustomer)]
    [OpenApiOperation("Get profit by customer report as a vector PDF document.", "")]
    public async Task<IActionResult> GetProfitByCustomerPdfAsync(
        [FromQuery] ProfitByCustomerFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetProfitByCustomerPdfAsync(filter, cancellationToken);
        string fileName = $"ProfitByCustomer_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("profit-by-item")]
    [MustHavePermission(AppAction.View, AppResource.ProfitByItem)]
    [OpenApiOperation("Get profit by item report data (FIFO costing).", "")]
    public async Task<HttpResponseDto<ProfitByItemResponse>> GetProfitByItemAsync(
        [FromQuery] ProfitByItemFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetProfitByItemAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("profit-by-item/pdf")]
    [MustHavePermission(AppAction.View, AppResource.ProfitByItem)]
    [OpenApiOperation("Get profit by item report as a vector PDF document.", "")]
    public async Task<IActionResult> GetProfitByItemPdfAsync(
        [FromQuery] ProfitByItemFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetProfitByItemPdfAsync(filter, cancellationToken);
        string fileName = $"ProfitByItem_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("sale-summary")]
    [MustHavePermission(AppAction.View, AppResource.SaleSummary)]
    [OpenApiOperation("Get day-wise or month-wise sale summary report data.", "")]
    public async Task<HttpResponseDto<SaleSummaryResponse>> GetSaleSummaryAsync(
        [FromQuery] SaleSummaryFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetSaleSummaryAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("sale-summary/pdf")]
    [MustHavePermission(AppAction.View, AppResource.SaleSummary)]
    [OpenApiOperation("Get day-wise or month-wise sale summary report as a vector PDF document.", "")]
    public async Task<IActionResult> GetSaleSummaryPdfAsync(
        [FromQuery] SaleSummaryFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetSaleSummaryPdfAsync(filter, cancellationToken);
        string groupTag = string.Equals(filter.GroupBy, "month", StringComparison.OrdinalIgnoreCase) ? "Monthly" : "Daily";
        string fileName = $"SaleSummary_{groupTag}_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("purchase-summary")]
    [MustHavePermission(AppAction.View, AppResource.PurchaseSummary)]
    [OpenApiOperation("Get day-wise or month-wise purchase summary report data.", "")]
    public async Task<HttpResponseDto<PurchaseSummaryResponse>> GetPurchaseSummaryAsync(
        [FromQuery] PurchaseSummaryFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetPurchaseSummaryAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("purchase-summary/pdf")]
    [MustHavePermission(AppAction.View, AppResource.PurchaseSummary)]
    [OpenApiOperation("Get day-wise or month-wise purchase summary report as a vector PDF document.", "")]
    public async Task<IActionResult> GetPurchaseSummaryPdfAsync(
        [FromQuery] PurchaseSummaryFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetPurchaseSummaryPdfAsync(filter, cancellationToken);
        string groupTag = string.Equals(filter.GroupBy, "month", StringComparison.OrdinalIgnoreCase) ? "Monthly" : "Daily";
        string fileName = $"PurchaseSummary_{groupTag}_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("customer-bill")]
    [MustHavePermission(AppAction.View, AppResource.CustomerBill)]
    [OpenApiOperation("Get customer bill report data.", "")]
    public async Task<HttpResponseDto<CustomerBillResponse>> GetCustomerBillAsync(
        [FromQuery] CustomerBillFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetCustomerBillAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("customer-bill/pdf")]
    [MustHavePermission(AppAction.View, AppResource.CustomerBill)]
    [OpenApiOperation("Get customer bill report as a vector PDF document.", "")]
    public async Task<IActionResult> GetCustomerBillPdfAsync(
        [FromQuery] CustomerBillFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetCustomerBillPdfAsync(filter, cancellationToken);
        string fileName = $"CustomerBill_{filter.Account}_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpPost("customer-bill/batch/pdf")]
    [MustHavePermission(AppAction.View, AppResource.CustomerBill)]
    [OpenApiOperation("Get batch/bulk customer bills compiled into a single vector PDF document.", "")]
    public async Task<IActionResult> GetCustomerBillBatchPdfAsync(
        [FromBody] CustomerBillBatchFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetCustomerBillBatchPdfAsync(filter, cancellationToken);
        string fileName = $"CustomerBillBatch_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("wanda-customer-bill")]
    [MustHavePermission(AppAction.View, AppResource.CustomerBill)]
    [OpenApiOperation("Get Wanda customer bill report data.", "")]
    public async Task<HttpResponseDto<WandaCustomerBillResponse>> GetWandaCustomerBillAsync(
        [FromQuery] CustomerBillFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetWandaCustomerBillAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("wanda-customer-bill/pdf")]
    [MustHavePermission(AppAction.View, AppResource.CustomerBill)]
    [OpenApiOperation("Get Wanda customer bill report as a vector PDF document.", "")]
    public async Task<IActionResult> GetWandaCustomerBillPdfAsync(
        [FromQuery] CustomerBillFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetWandaCustomerBillPdfAsync(filter, cancellationToken);
        string fileName = $"WandaCustomerBill_{filter.Account}_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpPost("wanda-customer-bill/batch/pdf")]
    [MustHavePermission(AppAction.View, AppResource.CustomerBill)]
    [OpenApiOperation("Get batch/bulk Wanda customer bills compiled into a single vector PDF document.", "")]
    public async Task<IActionResult> GetWandaCustomerBillBatchPdfAsync(
        [FromBody] CustomerBillBatchFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetWandaCustomerBillBatchPdfAsync(filter, cancellationToken);
        string fileName = $"WandaCustomerBillBatch_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("vendor-bill")]
    [MustHavePermission(AppAction.View, AppResource.VendorBill)]
    [OpenApiOperation("Get vendor bill report data.", "")]
    public async Task<HttpResponseDto<VendorBillResponse>> GetVendorBillAsync(
        [FromQuery] VendorBillFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetVendorBillAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("vendor-bill/pdf")]
    [MustHavePermission(AppAction.View, AppResource.VendorBill)]
    [OpenApiOperation("Get vendor bill report as a vector PDF document.", "")]
    public async Task<IActionResult> GetVendorBillPdfAsync(
        [FromQuery] VendorBillFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetVendorBillPdfAsync(filter, cancellationToken);
        string fileName = $"VendorBill_{filter.Account}_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpPost("vendor-bill/batch/pdf")]
    [MustHavePermission(AppAction.View, AppResource.VendorBill)]
    [OpenApiOperation("Get batch/bulk vendor bills compiled into a single vector PDF document.", "")]
    public async Task<IActionResult> GetVendorBillBatchPdfAsync(
        [FromBody] VendorBillBatchFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetVendorBillBatchPdfAsync(filter, cancellationToken);
        string fileName = $"VendorBillBatch_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("wanda-vendor-bill")]
    [MustHavePermission(AppAction.View, AppResource.VendorBill)]
    [OpenApiOperation("Get Wanda vendor bill report data.", "")]
    public async Task<HttpResponseDto<WandaVendorBillResponse>> GetWandaVendorBillAsync(
        [FromQuery] VendorBillFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetWandaVendorBillAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("wanda-vendor-bill/pdf")]
    [MustHavePermission(AppAction.View, AppResource.VendorBill)]
    [OpenApiOperation("Get Wanda vendor bill report as a vector PDF document.", "")]
    public async Task<IActionResult> GetWandaVendorBillPdfAsync(
        [FromQuery] VendorBillFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetWandaVendorBillPdfAsync(filter, cancellationToken);
        string fileName = $"WandaVendorBill_{filter.Account}_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpPost("wanda-vendor-bill/batch/pdf")]
    [MustHavePermission(AppAction.View, AppResource.VendorBill)]
    [OpenApiOperation("Get batch/bulk Wanda vendor bills compiled into a single vector PDF document.", "")]
    public async Task<IActionResult> GetWandaVendorBillBatchPdfAsync(
        [FromBody] VendorBillBatchFilter filter,
        CancellationToken cancellationToken)
    {
        filter.BaseUrl = ResolveBaseUrl(filter.BaseUrl);
        var pdfBytes = await _reportService.GetWandaVendorBillBatchPdfAsync(filter, cancellationToken);
        string fileName = $"WandaVendorBillBatch_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }


    [HttpGet("envelope")]
    [MustHavePermission(AppAction.View, AppResource.MiscReports, AppResource.EnvelopeReport)]
    [OpenApiOperation("Get envelope report data.", "")]
    public async Task<HttpResponseDto<List<EnvelopeLineResponse>>> GetEnvelopeAsync(
        [FromQuery] EnvelopeFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetEnvelopeAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("sale-bill")]
    [MustHavePermission(AppAction.View, AppResource.Sales)]
    [OpenApiOperation("Get sale bill report data.", "")]
    public async Task<HttpResponseDto<SaleBillResponse>> GetSaleBillAsync(
        [FromQuery] SaleBillFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetSaleBillAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("sale-bill/pdf")]
    [MustHavePermission(AppAction.View, AppResource.Sales)]
    [OpenApiOperation("Get sale bill / receipt report as a vector PDF document.", "")]
    public async Task<IActionResult> GetSaleBillPdfAsync(
        [FromQuery] SaleBillFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetSaleBillPdfAsync(filter, cancellationToken);
        string vNo = !string.IsNullOrWhiteSpace(filter.VoucherNo) ? filter.VoucherNo.Replace("/", "_").Replace("\\", "_") : "Sale";
        string fileName = $"SaleReceipt_{vNo}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("purchase-bill")]
    [MustHavePermission(AppAction.View, AppResource.Purchases)]
    [OpenApiOperation("Get purchase bill report data.", "")]
    public async Task<HttpResponseDto<PurchaseBillResponse>> GetPurchaseBillAsync(
        [FromQuery] PurchaseBillFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetPurchaseBillAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("purchase-ret-bill")]
    [MustHavePermission(AppAction.View, AppResource.PurchaseReturns)]
    [OpenApiOperation("Get purchase return bill report data.", "")]
    public async Task<HttpResponseDto<PurchaseBillResponse>> GetPurchaseRetBillAsync(
        [FromQuery] PurchaseBillFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetPurchaseRetBillAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("sale-ret-bill")]
    [MustHavePermission(AppAction.View, AppResource.SaleReturns)]
    [OpenApiOperation("Get sale return bill report data.", "")]
    public async Task<HttpResponseDto<SaleRetBillResponse>> GetSaleRetBillAsync(
        [FromQuery] SaleRetBillFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetSaleRetBillAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("purchase-supply-comparison")]
    [MustHavePermission(AppAction.View, AppResource.PurchaseSupplyComparison, "MilkComparison")]
    [OpenApiOperation("Get purchase vs sale supply comparison report data.", "")]
    public async Task<HttpResponseDto<PurchaseSupplyComparisonResponse>> GetPurchaseSupplyComparisonAsync(
        [FromQuery] PurchaseSupplyComparisonFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetPurchaseSupplyComparisonAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("purchase-supply-comparison/pdf")]
    [MustHavePermission(AppAction.View, AppResource.PurchaseSupplyComparison, "MilkComparison")]
    [OpenApiOperation("Get purchase vs sale supply comparison report as a vector PDF document.", "")]
    public async Task<IActionResult> GetPurchaseSupplyComparisonPdfAsync(
        [FromQuery] PurchaseSupplyComparisonFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetPurchaseSupplyComparisonPdfAsync(filter, cancellationToken);
        string fileName = $"PurchaseSupplyComparison_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("customer-balance-recovery")]
    [MustHavePermission(AppAction.View, AppResource.CustomerBalanceRecovery)]
    [OpenApiOperation("Get customer balance and recovery report data (clearing date reconciled).", "")]
    public async Task<HttpResponseDto<CustomerBalanceRecoveryResponse>> GetCustomerBalanceRecoveryAsync(
        [FromQuery] CustomerBalanceRecoveryFilter filter,
        CancellationToken cancellationToken)
    {
        var result = await _reportService.GetCustomerBalanceRecoveryAsync(filter, cancellationToken);
        return result.ToInformationResponse();
    }

    [HttpGet("customer-balance-recovery/pdf")]
    [MustHavePermission(AppAction.View, AppResource.CustomerBalanceRecovery)]
    [OpenApiOperation("Get customer balance and recovery report as a vector PDF document.", "")]
    public async Task<IActionResult> GetCustomerBalanceRecoveryPdfAsync(
        [FromQuery] CustomerBalanceRecoveryFilter filter,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetCustomerBalanceRecoveryPdfAsync(filter, cancellationToken);
        string fileName = $"CustomerBalanceRecovery_{filter.FromDate:yyyyMMdd}_{filter.ToDate:yyyyMMdd}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpPost("barcode/pdf")]
    [MustHavePermission(AppAction.View, AppResource.BarcodeReport, AppResource.InventoryItems)]
    [OpenApiOperation("Generate printable barcode stickers as a vector PDF document.", "")]
    public async Task<IActionResult> GenerateBarcodeLabelsPdfAsync(
        [FromBody] BarcodePrintRequest request,
        CancellationToken cancellationToken)
    {
        var pdfBytes = await _reportService.GetBarcodeLabelsPdfAsync(request, cancellationToken);
        string fileName = $"BarcodeLabels_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("barcode/pdf")]
    [MustHavePermission(AppAction.View, AppResource.BarcodeReport, AppResource.InventoryItems)]
    [OpenApiOperation("Generate single product printable barcode sticker as a vector PDF document via GET.", "")]
    public async Task<IActionResult> GetBarcodeLabelPdfAsync(
        [FromQuery] string? barcode,
        [FromQuery] string? title,
        [FromQuery] decimal rate = 0,
        [FromQuery] int copies = 1,
        [FromQuery] string layout = "ThermalRoll",
        CancellationToken cancellationToken = default)
    {
        var request = new BarcodePrintRequest
        {
            Layout = layout,
            Items = new List<BarcodePrintItemDto>
            {
                new()
                {
                    Barcode = barcode,
                    Title = title,
                    Rate = rate,
                    Copies = copies
                }
            }
        };

        var pdfBytes = await _reportService.GetBarcodeLabelsPdfAsync(request, cancellationToken);
        string fileName = $"BarcodeLabel_{barcode}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
        Response.Headers.Append("Content-Disposition", $"inline; filename=\"{fileName}\"");
        return File(pdfBytes, "application/pdf", fileName);
    }

    private string? ResolveBaseUrl(string? currentBaseUrl)
    {
        if (!string.IsNullOrWhiteSpace(currentBaseUrl))
            return currentBaseUrl;

        string? origin = Request.Headers["Origin"].FirstOrDefault() ?? Request.Headers["Referer"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(origin) && Uri.TryCreate(origin, UriKind.Absolute, out var uri))
        {
            return $"{uri.Scheme}://{uri.Authority}";
        }

        return null;
    }

}