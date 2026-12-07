using Microsoft.EntityFrameworkCore;
using Retailer.Application.Common.Persistence;
using Retailer.Application.Legacy.Dashboards;
using Retailer.Domain.Legacy;
using Retailer.Domain.Common.Enums;
using Retailer.Shared.Common.Constants;
using System.Globalization;

namespace Retailer.Infrastructure.Legacy.Dashboards;

internal class DashboardService : IDashboardService
{
    private readonly IRepository<GlEntry> _glRepository;
    private readonly IRepository<SaleMaster> _saleMasterRepository;
    private readonly IRepository<PurchaseMaster> _purchaseMasterRepository;
    private readonly IRepository<ItemTransaction> _itemTransactionRepository;
    private readonly IRepository<ChartOfAccount> _chartOfAccountRepository;
    private readonly IRepository<DefaultAccount> _defaultAccountRepository;
    private readonly IRepository<ItemDetail> _itemDetailRepository;

    public DashboardService(
        IRepository<GlEntry> glRepository,
        IRepository<SaleMaster> saleMasterRepository,
        IRepository<PurchaseMaster> purchaseMasterRepository,
        IRepository<ItemTransaction> itemTransactionRepository,
        IRepository<ChartOfAccount> chartOfAccountRepository,
        IRepository<DefaultAccount> defaultAccountRepository,
        IRepository<ItemDetail> itemDetailRepository)
    {
        _glRepository = glRepository;
        _saleMasterRepository = saleMasterRepository;
        _purchaseMasterRepository = purchaseMasterRepository;
        _itemTransactionRepository = itemTransactionRepository;
        _chartOfAccountRepository = chartOfAccountRepository;
        _defaultAccountRepository = defaultAccountRepository;
        _itemDetailRepository = itemDetailRepository;
    }

    public async Task<DashboardStatsDto> GetStatsAsync(DateOnly? fromDate, DateOnly? toDate, CancellationToken cancellationToken)
    {
        var (from, to) = ResolveDateRange(fromDate, toDate);
        var cashBankIds = (await GetCashAndBankAccountIdsAsync(cancellationToken)).ToList();

        var totalSales = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => ((x.VType == "SL" && x.VSeq == 1) || x.VType == "SP") && x.VDate >= from && x.VDate <= to)
            .SumAsync(x => x.Amount, cancellationToken);

        decimal cashAndBankIn = 0m;
        decimal cashAndBankOut = 0m;

        if (cashBankIds.Count > 0)
        {
            cashAndBankIn = await _glRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.VType != "Op" && x.VType != "CL"
                    && x.VDate >= from && x.VDate <= to
                    && x.DrAccountId != null && cashBankIds.Contains(x.DrAccountId)
                    && (x.CrAccountId == null || !cashBankIds.Contains(x.CrAccountId)))
                .SumAsync(x => x.Amount, cancellationToken);

            cashAndBankOut = await _glRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.VType != "Op" && x.VType != "CL"
                    && x.VDate >= from && x.VDate <= to
                    && x.CrAccountId != null && cashBankIds.Contains(x.CrAccountId)
                    && (x.DrAccountId == null || !cashBankIds.Contains(x.DrAccountId)))
                .SumAsync(x => x.Amount, cancellationToken);
        }

        var stockData = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate <= to || x.VType == "Op")
            .Where(x => !string.IsNullOrWhiteSpace(x.ItemId))
            .Where(x => x.Item != null && x.Item.ItemType != ItemType.Service)
            .GroupBy(x => x.ItemId)
            .Select(g => new
            {
                QtyBal = g.Sum(x => x.QtyIn - x.QtyOut),
                PosQtyBal = g.Where(x => (x.QtyIn - x.QtyOut) > 0).Sum(x => (decimal?)x.QtyIn - (decimal?)x.QtyOut) ?? 0,
                Amt = g.Where(x => x.TranType == "in").Sum(x => ((decimal?)x.QtyIn - (decimal?)x.QtyOut) * (decimal?)x.Rate) ?? 0
            })
            .ToListAsync(cancellationToken);

        var totalStockValue = stockData.Sum(x => x.QtyBal * (x.PosQtyBal == 0 ? 0 : x.Amt / x.PosQtyBal));

        return new DashboardStatsDto
        {
            TotalSalesMTD = totalSales,
            CashInMTD = cashAndBankIn,
            CashOutMTD = cashAndBankOut,
            TotalStockValue = totalStockValue
        };
    }

    public async Task<List<SalesTrendDto>> GetSalesTrendAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        string? granularity,
        CancellationToken cancellationToken)
    {
        var isDaily = string.Equals(granularity, "daily", StringComparison.OrdinalIgnoreCase);
        var (from, to) = ResolveDateRange(fromDate, toDate);

        if (isDaily)
        {
            var dailyFrom = from == to ? to.AddDays(-6) : from;
            if (to.DayNumber - dailyFrom.DayNumber > 365)
            {
                dailyFrom = to.AddDays(-365);
            }

            var dailySales = await _glRepository.GetAll()
                .AsNoTracking()
                .Where(x => ((x.VType == "SL" && x.VSeq == 1) || x.VType == "SP") && x.VDate >= dailyFrom && x.VDate <= to)
                .GroupBy(x => x.VDate)
                .Select(g => new { Date = g.Key, Total = g.Sum(x => x.Amount) })
                .ToDictionaryAsync(x => x.Date, x => x.Total, cancellationToken);

            var totalDays = to.DayNumber - dailyFrom.DayNumber + 1;
            return Enumerable.Range(0, totalDays)
                .Select(offset => dailyFrom.AddDays(offset))
                .Select(d => new SalesTrendDto
                {
                    Month = d.ToString("dd MMM", CultureInfo.InvariantCulture),
                    Sales = dailySales.TryGetValue(d, out var total) ? total : 0m
                })
                .ToList();
        }

        var (months, queryFrom) = ResolveMonthlyBuckets(from, to);
        var multiYear = months.First().Year != months.Last().Year;

        var salesTrendData = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => ((x.VType == "SL" && x.VSeq == 1) || x.VType == "SP") && x.VDate >= queryFrom && x.VDate <= to)
            .GroupBy(x => new { x.VDate.Year, x.VDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.Amount) })
            .ToListAsync(cancellationToken);

        return months.Select(m => new SalesTrendDto
        {
            Month = m.ToString(multiYear ? "MMM yy" : "MMM", CultureInfo.InvariantCulture),
            Sales = salesTrendData.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Total ?? 0m
        }).ToList();
    }

    public async Task<List<CashFlowTrendDto>> GetCashFlowTrendAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        string? granularity,
        CancellationToken cancellationToken)
    {
        var isDaily = string.Equals(granularity, "daily", StringComparison.OrdinalIgnoreCase);
        var (from, to) = ResolveDateRange(fromDate, toDate);
        var cashBankIds = (await GetCashAndBankAccountIdsAsync(cancellationToken)).ToList();

        if (isDaily)
        {
            var dailyFrom = from == to ? to.AddDays(-6) : from;
            if (to.DayNumber - dailyFrom.DayNumber > 365)
            {
                dailyFrom = to.AddDays(-365);
            }

            Dictionary<DateOnly, decimal> inByDate = new();
            Dictionary<DateOnly, decimal> outByDate = new();

            if (cashBankIds.Count > 0)
            {
                inByDate = await _glRepository.GetAll()
                    .AsNoTracking()
                    .Where(x => x.VType != "Op" && x.VType != "CL"
                        && x.VDate >= dailyFrom && x.VDate <= to
                        && x.DrAccountId != null && cashBankIds.Contains(x.DrAccountId)
                        && (x.CrAccountId == null || !cashBankIds.Contains(x.CrAccountId)))
                    .GroupBy(x => x.VDate)
                    .Select(g => new { Date = g.Key, Total = g.Sum(x => x.Amount) })
                    .ToDictionaryAsync(x => x.Date, x => x.Total, cancellationToken);

                outByDate = await _glRepository.GetAll()
                    .AsNoTracking()
                    .Where(x => x.VType != "Op" && x.VType != "CL"
                        && x.VDate >= dailyFrom && x.VDate <= to
                        && x.CrAccountId != null && cashBankIds.Contains(x.CrAccountId)
                        && (x.DrAccountId == null || !cashBankIds.Contains(x.DrAccountId)))
                    .GroupBy(x => x.VDate)
                    .Select(g => new { Date = g.Key, Total = g.Sum(x => x.Amount) })
                    .ToDictionaryAsync(x => x.Date, x => x.Total, cancellationToken);
            }

            var totalDays = to.DayNumber - dailyFrom.DayNumber + 1;
            return Enumerable.Range(0, totalDays)
                .Select(offset => dailyFrom.AddDays(offset))
                .Select(d => new CashFlowTrendDto
                {
                    Month = d.ToString("dd MMM", CultureInfo.InvariantCulture),
                    CashIn = inByDate.TryGetValue(d, out var cin) ? cin : 0m,
                    CashOut = outByDate.TryGetValue(d, out var cout) ? cout : 0m
                })
                .ToList();
        }

        var (months, queryFrom) = ResolveMonthlyBuckets(from, to);
        var multiYear = months.First().Year != months.Last().Year;

        var cashInTrendData = cashBankIds.Count == 0
            ? new()
            : await _glRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.VType != "Op" && x.VType != "CL"
                    && x.VDate >= queryFrom && x.VDate <= to
                    && x.DrAccountId != null && cashBankIds.Contains(x.DrAccountId)
                    && (x.CrAccountId == null || !cashBankIds.Contains(x.CrAccountId)))
                .GroupBy(x => new { x.VDate.Year, x.VDate.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.Amount) })
                .ToListAsync(cancellationToken);

        var cashOutTrendData = cashBankIds.Count == 0
            ? new()
            : await _glRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.VType != "Op" && x.VType != "CL"
                    && x.VDate >= queryFrom && x.VDate <= to
                    && x.CrAccountId != null && cashBankIds.Contains(x.CrAccountId)
                    && (x.DrAccountId == null || !cashBankIds.Contains(x.DrAccountId)))
                .GroupBy(x => new { x.VDate.Year, x.VDate.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(x => x.Amount) })
                .ToListAsync(cancellationToken);

        return months.Select(m => new CashFlowTrendDto
        {
            Month = m.ToString(multiYear ? "MMM yy" : "MMM", CultureInfo.InvariantCulture),
            CashIn = cashInTrendData.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Total ?? 0m,
            CashOut = cashOutTrendData.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month)?.Total ?? 0m
        }).ToList();
    }

    public async Task<List<ExpenseCategoryDto>> GetExpensesByCategoryAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var (from, to) = ResolveDateRange(fromDate, toDate);
        var allAccounts = await _chartOfAccountRepository.GetAll().AsNoTracking().ToListAsync(cancellationToken);

        var expenseDetailAccounts = allAccounts
            .Where(x => IsDescendantOf(x, ChartOfAccountConstants.RootIds.Expenses, allAccounts) && x.AccLevel == ChartOfAccountConstants.Levels.Detail)
            .ToList();
        var expenseAccountIds = expenseDetailAccounts.Select(x => x.Id).ToList();

        var expenseEntries = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate >= from && x.VDate <= to)
            .Where(x => expenseAccountIds.Contains(x.DrAccountId!))
            .GroupBy(x => x.DrAccountId)
            .Select(g => new { AccountId = g.Key, Total = g.Sum(x => x.Amount) })
            .ToListAsync(cancellationToken);

        return expenseEntries
            .Select(g => new ExpenseCategoryDto
            {
                Category = allAccounts.First(a => a.Id == g.AccountId).Title,
                Value = g.Total
            })
            .OrderByDescending(x => x.Value)
            .Take(5)
            .ToList();
    }

    public async Task<List<RecentExpenseDto>> GetRecentExpensesAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var allAccounts = await _chartOfAccountRepository.GetAll().AsNoTracking().ToListAsync(cancellationToken);
        var expenseDetailAccounts = allAccounts
            .Where(x => IsDescendantOf(x, ChartOfAccountConstants.RootIds.Expenses, allAccounts) && x.AccLevel == ChartOfAccountConstants.Levels.Detail)
            .ToList();
        var expenseAccountIds = expenseDetailAccounts.Select(x => x.Id).ToList();

        var query = _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => expenseAccountIds.Contains(x.DrAccountId!));

        if (fromDate.HasValue)
            query = query.Where(x => x.VDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(x => x.VDate <= toDate.Value);

        return await query
            .OrderByDescending(x => x.VDate)
            .ThenByDescending(x => x.CreatedOn)
            .Take(5)
            .Select(x => new RecentExpenseDto
            {
                Id = x.VoucherNo,
                Category = x.DrAccount != null ? x.DrAccount.Title : x.DrAccountId!,
                Date = x.VDate,
                Amount = x.Amount
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<List<StockStatusDto>> GetStockStatusAsync(DateOnly? toDate, CancellationToken cancellationToken)
    {
        var asOf = toDate ?? DateOnly.FromDateTime(DateTime.Today);
        var stockData = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate <= asOf || x.VType == "Op")
            .Where(x => !string.IsNullOrWhiteSpace(x.ItemId))
            .Where(x => x.Item != null && x.Item.ItemType != ItemType.Service)
            .GroupBy(x => x.ItemId)
            .Select(g => new
            {
                ItemId = g.Key,
                QtyBal = g.Sum(x => x.QtyIn - x.QtyOut),
                PosQtyBal = g.Where(x => (x.QtyIn - x.QtyOut) > 0).Sum(x => (decimal?)x.QtyIn - (decimal?)x.QtyOut) ?? 0,
                Amt = g.Where(x => x.TranType == "in").Sum(x => ((decimal?)x.QtyIn - (decimal?)x.QtyOut) * (decimal?)x.Rate) ?? 0
            })
            .ToListAsync(cancellationToken);

        var itemInfos = await _itemDetailRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.ItemType != ItemType.Service)
            .Select(x => new { x.Id, x.Title, x.Barcode, x.LowStockAlert, x.LowStockQty })
            .ToDictionaryAsync(x => x.Id, x => x, cancellationToken);

        return stockData
            .Where(x => itemInfos.ContainsKey(x.ItemId!))
            .Select(x =>
            {
                var info = itemInfos[x.ItemId!];
                var rate = x.PosQtyBal == 0 ? 0 : x.Amt / x.PosQtyBal;
                string status;
                if (x.QtyBal <= 0)
                {
                    status = "Out of Stock";
                }
                else if (info.LowStockAlert == true && info.LowStockQty.HasValue && x.QtyBal <= info.LowStockQty.Value)
                {
                    status = "Low Stock";
                }
                else
                {
                    status = "In Stock";
                }

                return new StockStatusDto
                {
                    Code = info.Barcode ?? x.ItemId,
                    Name = info.Title,
                    Qty = x.QtyBal,
                    Value = x.QtyBal * rate,
                    Status = status,
                    LowStockQty = info.LowStockQty,
                    LowStockAlert = info.LowStockAlert
                };
            })
            .OrderByDescending(x => x.Value)
            .Take(5)
            .ToList();
    }

    public async Task<List<RecentPaymentDto>> GetRecentPaymentsAsync(
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken)
    {
        var cashBankSet = await GetCashAndBankAccountIdsAsync(cancellationToken);
        var cashBankIds = cashBankSet.ToList();
        if (cashBankIds.Count == 0)
            return new List<RecentPaymentDto>();

        var query = _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VType != "Op" && x.VType != "CL")
            .Where(x =>
                (x.DrAccountId != null && cashBankIds.Contains(x.DrAccountId) && (x.CrAccountId == null || !cashBankIds.Contains(x.CrAccountId)))
                || (x.CrAccountId != null && cashBankIds.Contains(x.CrAccountId) && (x.DrAccountId == null || !cashBankIds.Contains(x.DrAccountId))));

        if (fromDate.HasValue)
            query = query.Where(x => x.VDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(x => x.VDate <= toDate.Value);

        var rows = await query
            .OrderByDescending(x => x.VDate)
            .ThenByDescending(x => x.CreatedOn)
            .Take(5)
            .Select(x => new
            {
                Id = x.VType + "-" + x.VoucherNo,
                x.VDate,
                x.DrAccountId,
                DrTitle = x.DrAccount != null ? x.DrAccount.Title : x.DrAccountId,
                x.CrAccountId,
                CrTitle = x.CrAccount != null ? x.CrAccount.Title : x.CrAccountId,
                x.Amount
            })
            .ToListAsync(cancellationToken);

        return rows.Select(x =>
        {
            var isIn = x.DrAccountId != null && cashBankSet.Contains(x.DrAccountId);
            return new RecentPaymentDto
            {
                Id = x.Id,
                Date = x.VDate,
                Party = (isIn ? x.CrTitle : x.DrTitle) ?? "Unknown",
                Type = isIn ? "In" : "Out",
                Amount = x.Amount,
                Status = "Completed"
            };
        }).ToList();
    }

    private static (DateOnly FromDate, DateOnly ToDate) ResolveDateRange(DateOnly? fromDate, DateOnly? toDate)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var resolvedTo = toDate ?? today;
        var resolvedFrom = fromDate ?? new DateOnly(resolvedTo.Year, resolvedTo.Month, 1);
        if (resolvedFrom > resolvedTo)
        {
            (resolvedFrom, resolvedTo) = (resolvedTo, resolvedFrom);
        }
        return (resolvedFrom, resolvedTo);
    }

    private static (List<DateOnly> Months, DateOnly QueryFrom) ResolveMonthlyBuckets(DateOnly from, DateOnly to)
    {
        var startMonth = new DateOnly(from.Year, from.Month, 1);
        var endMonth = new DateOnly(to.Year, to.Month, 1);

        DateOnly queryFrom;
        if (startMonth == endMonth)
        {
            // Single-month range (e.g. default This Month or Today): show 7-month trend ending at endMonth
            startMonth = endMonth.AddMonths(-6);
            queryFrom = startMonth;
        }
        else
        {
            queryFrom = from;
        }

        var months = new List<DateOnly>();
        var cursor = startMonth;
        while (cursor <= endMonth)
        {
            months.Add(cursor);
            cursor = cursor.AddMonths(1);
        }

        return (months, queryFrom);
    }

    private async Task<HashSet<string>> GetCashAndBankAccountIdsAsync(CancellationToken cancellationToken)
    {
        var cbDefaults = await _defaultAccountRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.Title == ChartOfAccountConstants.DefaultAccountTitles.Cash
                     || x.Title == ChartOfAccountConstants.DefaultAccountTitles.Bank
                     || x.Title == ChartOfAccountConstants.DefaultAccountTitles.Banks)
            .Select(x => new { x.AccountId, x.MapAccountId })
            .ToListAsync(cancellationToken);

        var allAccounts = await _chartOfAccountRepository.GetAll()
            .AsNoTracking()
            .Select(x => new { x.Id, x.ParentId, x.AccLevel })
            .ToListAsync(cancellationToken);

        var accountMap = allAccounts.ToDictionary(x => x.Id, x => x);
        var prefixes = new HashSet<string>(StringComparer.Ordinal)
        {
            ChartOfAccountConstants.Prefixes.CashBanks,
            ChartOfAccountConstants.Prefixes.Cash,
            ChartOfAccountConstants.Prefixes.Banks
        };

        foreach (var def in cbDefaults)
        {
            if (!string.IsNullOrWhiteSpace(def.MapAccountId))
            {
                prefixes.Add(def.MapAccountId);
            }
            else if (!string.IsNullOrWhiteSpace(def.AccountId))
            {
                if (accountMap.TryGetValue(def.AccountId, out var acc)
                    && acc.AccLevel == ChartOfAccountConstants.Levels.Detail
                    && !string.IsNullOrWhiteSpace(acc.ParentId))
                {
                    prefixes.Add(acc.ParentId);
                }
                else
                {
                    prefixes.Add(def.AccountId);
                }
            }
        }

        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var acc in allAccounts)
        {
            if (acc.AccLevel == ChartOfAccountConstants.Levels.Detail
                && prefixes.Any(p => acc.Id.StartsWith(p, StringComparison.Ordinal) || acc.ParentId == p))
            {
                result.Add(acc.Id);
            }
        }

        foreach (var def in cbDefaults)
        {
            if (!string.IsNullOrWhiteSpace(def.AccountId))
            {
                result.Add(def.AccountId);
            }
        }

        return result;
    }

    private bool IsDescendantOf(ChartOfAccount account, string rootId, List<ChartOfAccount> allAccounts)
    {
        var current = account;
        while (current != null)
        {
            if (current.Id == rootId) return true;
            if (string.IsNullOrEmpty(current.ParentId)) break;
            current = allAccounts.FirstOrDefault(a => a.Id == current.ParentId);
        }
        return false;
    }
}
