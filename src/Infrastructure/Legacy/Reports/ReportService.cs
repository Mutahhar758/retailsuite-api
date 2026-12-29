using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using Retailer.Application.Common.Exceptions;
using Retailer.Application.Common.Interfaces;
using Retailer.Application.Common.Persistence;
using Retailer.Application.Legacy.Inventory;
using Retailer.Application.Legacy.Reports;
using Retailer.Domain.Legacy;
using Retailer.Domain.Common.Enums;
using Retailer.Infrastructure.Legacy.Inventory;
using Retailer.Infrastructure.Reporting.QuestPdf.Documents;
using Retailer.Infrastructure.Reporting.QuestPdf.Models;
using Retailer.Shared.Common.Constants;

namespace Retailer.Infrastructure.Legacy.Reports;

internal partial class ReportService : IReportService
{
    private static string FormatDefaultUnitQty(decimal qty, string? unitTitle)
    {
        if (qty == 0m)
            return "0";
        var unit = unitTitle?.Trim() ?? string.Empty;
        var numText = qty % 1m == 0m ? qty.ToString("N0") : qty.ToString("#,##0.###");
        return string.IsNullOrWhiteSpace(unit) ? numText : $"{numText} {unit}";
    }

    private readonly IRepository<GlEntry> _glRepository;
    private readonly IRepository<ChartOfAccount> _chartOfAccountRepository;
    private readonly IRepository<ItemTransaction> _itemTransactionRepository;
    private readonly IRepository<ItemDetail> _itemDetailRepository;
    private readonly IRepository<Unit> _unitRepository;
    private readonly IRepository<Sale> _saleRepository;
    private readonly IRepository<SaleMaster> _saleMasterRepository;
    private readonly IRepository<SalePayment> _salePaymentRepository;
    private readonly IRepository<SaleSupplyDetail> _saleSupplyDetailRepository;
    private readonly IRepository<SaleSupplyMaster> _saleSupplyMasterRepository;
    private readonly IRepository<CustomerDetail> _customerDetailRepository;
    private readonly IRepository<CompanyDetail> _companyDetailRepository;
    private readonly IRepository<PurchaseDetail> _purchaseDetailRepository;
    private readonly IRepository<PurchaseMaster> _purchaseMasterRepository;
    private readonly IRepository<SupplierDetail> _supplierDetailRepository;
    private readonly IRepository<PurchaseRetDetail> _purchaseRetDetailRepository;
    private readonly IRepository<PurchaseRetMaster> _purchaseRetMasterRepository;
    private readonly IRepository<SaleRetDetail> _saleRetDetailRepository;
    private readonly IRepository<SaleRetMaster> _saleRetMasterRepository;
    private readonly IRepository<DefaultAccount> _defaultAccountRepository;
    private readonly IRepository<Setting> _settingRepository;
    private readonly IRepository<TransactionFifoMapping> _fifoMappingRepository;
    private readonly IFifoCostingService _fifoCostingService;
    private readonly ICurrentTenant _currentTenant;

    public ReportService(
        IRepository<GlEntry> glRepository,
        IRepository<ChartOfAccount> chartOfAccountRepository,
        IRepository<ItemTransaction> itemTransactionRepository,
        IRepository<ItemDetail> itemDetailRepository,
        IRepository<Unit> unitRepository,
        IRepository<Sale> saleRepository,
        IRepository<SaleMaster> saleMasterRepository,
        IRepository<SalePayment> salePaymentRepository,
        IRepository<SaleSupplyDetail> saleSupplyDetailRepository,
        IRepository<SaleSupplyMaster> saleSupplyMasterRepository,
        IRepository<CustomerDetail> customerDetailRepository,
        IRepository<CompanyDetail> companyDetailRepository,
        IRepository<PurchaseDetail> purchaseDetailRepository,
        IRepository<PurchaseMaster> purchaseMasterRepository,
        IRepository<SupplierDetail> supplierDetailRepository,
        IRepository<PurchaseRetDetail> purchaseRetDetailRepository,
        IRepository<PurchaseRetMaster> purchaseRetMasterRepository,
        IRepository<SaleRetDetail> saleRetDetailRepository,
        IRepository<SaleRetMaster> saleRetMasterRepository,
        IRepository<DefaultAccount> defaultAccountRepository,
        IRepository<Setting> settingRepository,
        IRepository<TransactionFifoMapping> fifoMappingRepository,
        IFifoCostingService fifoCostingService,
        ICurrentTenant currentTenant)
    {
        _glRepository = glRepository;
        _chartOfAccountRepository = chartOfAccountRepository;
        _itemTransactionRepository = itemTransactionRepository;
        _itemDetailRepository = itemDetailRepository;
        _unitRepository = unitRepository;
        _saleRepository = saleRepository;
        _saleMasterRepository = saleMasterRepository;
        _salePaymentRepository = salePaymentRepository;
        _saleSupplyDetailRepository = saleSupplyDetailRepository;
        _saleSupplyMasterRepository = saleSupplyMasterRepository;
        _customerDetailRepository = customerDetailRepository;
        _companyDetailRepository = companyDetailRepository;
        _purchaseDetailRepository = purchaseDetailRepository;
        _purchaseMasterRepository = purchaseMasterRepository;
        _supplierDetailRepository = supplierDetailRepository;
        _purchaseRetDetailRepository = purchaseRetDetailRepository;
        _purchaseRetMasterRepository = purchaseRetMasterRepository;
        _saleRetDetailRepository = saleRetDetailRepository;
        _saleRetMasterRepository = saleRetMasterRepository;
        _defaultAccountRepository = defaultAccountRepository;
        _settingRepository = settingRepository;
        _fifoMappingRepository = fifoMappingRepository;
        _fifoCostingService = fifoCostingService;
        _currentTenant = currentTenant;
    }

    public async Task<List<AccountStatementLineResponse>> GetAccountStatementAsync(AccountStatementFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.Account))
            throw new BadRequestException("Account is required.");

        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        bool useClearingDate = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase);

        var openingBalance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) < filter.FromDate))
            .Select(x => (x.DrAccountId == filter.Account ? x.Amount : 0m) - (x.CrAccountId == filter.Account ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        var entries = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                && x.VType != "Op")
            .Select(x => new
            {
                VDate = useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate,
                x.VType,
                x.VoucherNo,
                x.VSeq,
                x.Amount,
                x.DrAccountId,
                x.CrAccountId,
                x.Remarks
            })
            .ToListAsync(cancellationToken);

        var counterpartIds = entries
            .Select(x => x.DrAccountId == filter.Account ? x.CrAccountId : x.DrAccountId)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();

        var titleMap = counterpartIds.Count == 0
            ? new Dictionary<string, string>()
            : await _chartOfAccountRepository.GetAll()
                .AsNoTracking()
                .Where(x => counterpartIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Title, cancellationToken);

        var movementLines = entries
            .Select(x =>
            {
                var counterpartId = x.DrAccountId == filter.Account ? x.CrAccountId : x.DrAccountId;
                var counterpartTitle = !string.IsNullOrWhiteSpace(counterpartId) && titleMap.TryGetValue(counterpartId, out var title)
                    ? title
                    : string.Empty;
                var particular = counterpartTitle + "  " + (x.Remarks ?? string.Empty);

                return new
                {
                    x.VDate,
                    VNo = x.VType + "-" + x.VoucherNo,
                    x.VSeq,
                    Particular = particular,
                    Dr = x.DrAccountId == filter.Account ? x.Amount : 0m,
                    Cr = x.CrAccountId == filter.Account ? x.Amount : 0m
                };
            })
            .GroupBy(x => new { x.VDate, x.VNo, x.VSeq, x.Particular })
            .Select(g => new AccountStatementLineResponse
            {
                VDate = g.Key.VDate,
                VNo = g.Key.VNo,
                VSeq = g.Key.VSeq,
                Particular = g.Key.Particular,
                Dr = g.Sum(x => x.Dr),
                Cr = g.Sum(x => x.Cr)
            })
            .Where(x => (x.Dr - x.Cr) != 0)
            .OrderBy(x => x.VDate)
            .ThenBy(x => x.VNo)
            .ThenBy(x => x.VSeq)
            .ToList();

        var result = new List<AccountStatementLineResponse>
        {
            new AccountStatementLineResponse
            {
                VDate = filter.FromDate.AddDays(-1),
                VNo = null,
                VSeq = 0,
                Particular = "Openning Balance",
                Dr = openingBalance >= 0 ? openingBalance : 0,
                Cr = openingBalance < 0 ? -openingBalance : 0
            }
        };

        result.AddRange(movementLines);
        return result;
    }

    public async Task<byte[]> GetAccountStatementPdfAsync(AccountStatementFilter filter, CancellationToken cancellationToken)
    {
        var lines = await GetAccountStatementAsync(filter, cancellationToken);

        var companyName = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .Select(x => x.CompanyName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Retail Suite Enterprise";

        var accountTitle = await _chartOfAccountRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.Id == filter.Account)
            .Select(x => x.Title)
            .FirstOrDefaultAsync(cancellationToken) ?? filter.Account;

        decimal runningBalance = 0;
        var items = new List<AccountStatementReportItem>();
        foreach (var line in lines)
        {
            runningBalance += (line.Dr - line.Cr);
            items.Add(new AccountStatementReportItem
            {
                Date = line.VDate,
                VoucherNo = line.VNo ?? string.Empty,
                Particular = line.Particular ?? string.Empty,
                Debit = line.Dr,
                Credit = line.Cr,
                Balance = runningBalance
            });
        }

        var header = new AccountStatementHeader
        {
            CompanyName = companyName,
            AccountTitle = accountTitle,
            AccountCode = filter.Account,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            DateBasis = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase) ? "Clearing Date" : "Voucher Date",
            OpeningBalance = lines.Count > 0 ? (lines[0].Dr - lines[0].Cr) : 0,
            TotalDebit = items.Sum(x => x.Debit),
            TotalCredit = items.Sum(x => x.Credit),
            ClosingBalance = runningBalance,
            GeneratedAt = DateTime.Now,
            BaseUrl = filter.BaseUrl
        };

        var document = new AccountStatementDocument(header, items);
        return document.GeneratePdf();
    }

    public async Task<List<AccountStatementWithDueLineResponse>> GetAccountStatementWithDueAsync(AccountStatementFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.Account))
            throw new BadRequestException("Account is required.");

        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        bool useClearingDate = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase);

        var openingBalance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) < filter.FromDate))
            .Select(x => (x.DrAccountId == filter.Account ? x.Amount : 0m) - (x.CrAccountId == filter.Account ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        var entries = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                && x.VType != "Op")
            .Select(x => new
            {
                VDate = useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate,
                x.VType,
                x.VoucherNo,
                x.VSeq,
                x.Amount,
                x.DrAccountId,
                x.CrAccountId,
                x.Remarks
            })
            .ToListAsync(cancellationToken);

        var counterpartIds = entries
            .Select(x => x.DrAccountId == filter.Account ? x.CrAccountId : x.DrAccountId)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();

        var titleMap = counterpartIds.Count == 0
            ? new Dictionary<string, string>()
            : await _chartOfAccountRepository.GetAll()
                .AsNoTracking()
                .Where(x => counterpartIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Title, cancellationToken);

        var movementLines = entries
            .Select(x =>
            {
                var counterpartId = x.DrAccountId == filter.Account ? x.CrAccountId : x.DrAccountId;
                var counterpartTitle = !string.IsNullOrWhiteSpace(counterpartId) && titleMap.TryGetValue(counterpartId, out var title)
                    ? title
                    : string.Empty;
                var particular = counterpartTitle + "  " + (x.Remarks ?? string.Empty);

                return new
                {
                    x.VDate,
                    VNo = x.VType + "-" + x.VoucherNo,
                    x.VSeq,
                    Particular = particular,
                    Dr = x.DrAccountId == filter.Account ? x.Amount : 0m,
                    Cr = x.CrAccountId == filter.Account ? x.Amount : 0m
                };
            })
            .GroupBy(x => new { x.VDate, x.VNo, x.VSeq, x.Particular })
            .Select(g => new AccountStatementWithDueLineResponse
            {
                VDate = g.Key.VDate,
                VNo = g.Key.VNo,
                VSeq = g.Key.VSeq,
                Particular = g.Key.Particular,
                Dr = g.Sum(x => x.Dr),
                Cr = g.Sum(x => x.Cr),
                DueDays = null
            })
            .Where(x => (x.Dr - x.Cr) != 0)
            .OrderBy(x => x.VDate)
            .ThenBy(x => x.VNo)
            .ThenBy(x => x.VSeq)
            .ToList();

        var result = new List<AccountStatementWithDueLineResponse>
        {
            new AccountStatementWithDueLineResponse
            {
                VDate = filter.FromDate.AddDays(-1),
                VNo = null,
                VSeq = 0,
                Particular = "Openning Balance",
                Dr = openingBalance >= 0 ? openingBalance : 0,
                Cr = openingBalance < 0 ? -openingBalance : 0,
                DueDays = null
            }
        };

        result.AddRange(movementLines);

        var totalBalance = result.Sum(x => x.Dr - x.Cr);
        var dueBalance = totalBalance;

        if (totalBalance > 0)
        {
            for (int i = result.Count - 1; i >= 0 && dueBalance > 0; i--)
            {
                var line = result[i];
                if (!string.IsNullOrWhiteSpace(line.VNo) && line.Dr > 0)
                {
                    line.DueDays = filter.ToDate.DayNumber - line.VDate.DayNumber;
                    dueBalance -= (line.Dr - line.Cr);
                }
            }
        }
        else if (totalBalance < 0)
        {
            for (int i = result.Count - 1; i >= 0 && dueBalance < 0; i--)
            {
                var line = result[i];
                if (!string.IsNullOrWhiteSpace(line.VNo) && line.Cr > 0)
                {
                    line.DueDays = filter.ToDate.DayNumber - line.VDate.DayNumber;
                    dueBalance += (line.Dr + line.Cr);
                }
            }
        }

        return result
            .OrderBy(x => x.VDate)
            .ThenBy(x => x.VNo)
            .ThenBy(x => x.VSeq)
            .ToList();
    }

    public async Task<byte[]> GetAccountStatementWithDuePdfAsync(AccountStatementFilter filter, CancellationToken cancellationToken)
    {
        var lines = await GetAccountStatementWithDueAsync(filter, cancellationToken);

        var companyName = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .Select(x => x.CompanyName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Retail Suite Enterprise";

        var accountTitle = await _chartOfAccountRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.Id == filter.Account)
            .Select(x => x.Title)
            .FirstOrDefaultAsync(cancellationToken) ?? filter.Account;

        decimal runningBalance = 0;
        var items = new List<AccountStatementWithDueReportItem>();
        foreach (var line in lines)
        {
            runningBalance += (line.Dr - line.Cr);
            DateOnly? dueDate = line.DueDays.HasValue ? line.VDate.AddDays(line.DueDays.Value) : null;
            items.Add(new AccountStatementWithDueReportItem
            {
                Date = line.VDate,
                VoucherNo = line.VNo ?? string.Empty,
                Particular = line.Particular ?? string.Empty,
                Debit = line.Dr,
                Credit = line.Cr,
                Balance = runningBalance,
                DueDays = line.DueDays,
                DueDate = dueDate
            });
        }

        var header = new AccountStatementWithDueHeader
        {
            CompanyName = companyName,
            AccountTitle = accountTitle,
            AccountCode = filter.Account,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            DateBasis = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase) ? "Clearing Date" : "Voucher Date",
            OpeningBalance = lines.Count > 0 ? (lines[0].Dr - lines[0].Cr) : 0,
            TotalDebit = items.Sum(x => x.Debit),
            TotalCredit = items.Sum(x => x.Credit),
            ClosingBalance = runningBalance,
            GeneratedAt = DateTime.Now,
            BaseUrl = filter.BaseUrl
        };

        var document = new AccountStatementWithDueDocument(header, items);
        return document.GeneratePdf();
    }

    public async Task<List<BalanceDetailLineResponse>> GetBalanceDetailAsync(BalanceDetailFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.Account))
            throw new BadRequestException("Account is required.");

        var childAccounts = await _chartOfAccountRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.AccLevel == 5 && x.ParentId == filter.Account)
            .Select(x => new { x.Id, x.Title })
            .ToListAsync(cancellationToken);

        if (childAccounts.Count == 0)
            return new List<BalanceDetailLineResponse>();

        var accountIds = childAccounts.Select(x => x.Id).ToList();

        var balances = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.VDate <= filter.ToDate || x.VType == "Op")
                && (accountIds.Contains(x.DrAccountId!) || accountIds.Contains(x.CrAccountId!)))
            .Select(x => new
            {
                x.DrAccountId,
                x.CrAccountId,
                x.Amount
            })
            .ToListAsync(cancellationToken);

        var balanceMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < balances.Count; i++)
        {
            var dr = balances[i].DrAccountId;
            var cr = balances[i].CrAccountId;
            var amount = balances[i].Amount;

            if (!string.IsNullOrWhiteSpace(dr) && accountIds.Contains(dr))
            {
                decimal current;
                balanceMap.TryGetValue(dr, out current);
                balanceMap[dr] = current + amount;
            }

            if (!string.IsNullOrWhiteSpace(cr) && accountIds.Contains(cr))
            {
                decimal current;
                balanceMap.TryGetValue(cr, out current);
                balanceMap[cr] = current - amount;
            }
        }

        return childAccounts
            .Select(x => new BalanceDetailLineResponse
            {
                Account = x.Title,
                Balance = balanceMap.ContainsKey(x.Id) ? balanceMap[x.Id] : 0m
            })
            .Where(x => x.Balance != 0)
            .OrderBy(x => x.Account)
            .ToList();
    }

    public async Task<byte[]> GetBalanceDetailPdfAsync(BalanceDetailFilter filter, CancellationToken cancellationToken)
    {
        var rawLines = await GetBalanceDetailAsync(filter, cancellationToken);

        var companyName = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .Select(x => x.CompanyName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Retail Suite Enterprise";

        string headTitle = filter.Account;
        var parentAcc = await _chartOfAccountRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == filter.Account, cancellationToken);
        if (parentAcc != null && !string.IsNullOrWhiteSpace(parentAcc.Title))
            headTitle = parentAcc.Title;

        var items = new List<AccountBalanceReportItem>();
        int index = 1;
        foreach (var line in rawLines)
        {
            decimal debit = line.Balance > 0 ? line.Balance : 0m;
            decimal credit = line.Balance < 0 ? Math.Abs(line.Balance) : 0m;
            items.Add(new AccountBalanceReportItem
            {
                Index = index++,
                AccountTitle = line.Account,
                Debit = debit,
                Credit = credit,
                Balance = line.Balance
            });
        }

        var header = new AccountBalanceHeader
        {
            CompanyName = companyName,
            AccountHeadTitle = headTitle,
            AccountHeadId = filter.Account,
            AsOnDate = filter.ToDate,
            TotalAccounts = items.Count,
            TotalDebit = items.Sum(x => x.Debit),
            TotalCredit = items.Sum(x => x.Credit),
            GeneratedAt = DateTime.Now
        };

        var document = new AccountBalanceDocument(header, items);
        return document.GeneratePdf();
    }

    public async Task<List<TrialBalanceLineResponse>> GetTrialBalanceAsync(TrialBalanceFilter filter, CancellationToken cancellationToken)
    {
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var allAccounts = await _chartOfAccountRepository.GetAll()
            .AsNoTracking()
            .Select(x => new { x.Id, x.Title, x.ParentId, x.AccLevel })
            .ToListAsync(cancellationToken);

        var detailAccounts = allAccounts
            .Where(x => x.AccLevel == 5)
            .ToList();

        if (detailAccounts.Count == 0)
            return new List<TrialBalanceLineResponse>();

        var accountIds = detailAccounts.Select(x => x.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var glQuery = _glRepository.GetAll()
            .AsNoTracking()
            .Where(x =>
                (accountIds.Contains(x.DrAccountId!) || accountIds.Contains(x.CrAccountId!))
                && (
                    x.VType == "Op"
                    || (x.VDate >= filter.FromDate && x.VDate <= filter.ToDate)
                    || x.VDate <= filter.ToDate
                    || x.VDate < filter.FromDate));

        if (filter.ExcludeClosingEntries)
        {
            glQuery = glQuery.Where(x => x.VType != "CL");
        }

        var gl = await glQuery
            .Select(x => new
            {
                x.VDate,
                x.VType,
                x.Amount,
                x.DrAccountId,
                x.CrAccountId
            })
            .ToListAsync(cancellationToken);

        var pri = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var dr = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var cr = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var cur = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < gl.Count; i++)
        {
            var e = gl[i];
            var drAcc = e.DrAccountId;
            var crAcc = e.CrAccountId;
            var amount = e.Amount;

            var isPri = e.VType == "Op" || e.VDate < filter.FromDate;
            var isRange = e.VType != "Op" && e.VDate >= filter.FromDate && e.VDate <= filter.ToDate;
            var isCur = e.VType == "Op" || e.VDate <= filter.ToDate;

            if (!string.IsNullOrWhiteSpace(drAcc) && accountIds.Contains(drAcc))
            {
                if (isPri)
                    pri[drAcc] = (pri.ContainsKey(drAcc) ? pri[drAcc] : 0m) + amount;
                if (isRange)
                    dr[drAcc] = (dr.ContainsKey(drAcc) ? dr[drAcc] : 0m) + amount;
                if (isCur)
                    cur[drAcc] = (cur.ContainsKey(drAcc) ? cur[drAcc] : 0m) + amount;
            }

            if (!string.IsNullOrWhiteSpace(crAcc) && accountIds.Contains(crAcc))
            {
                if (isPri)
                    pri[crAcc] = (pri.ContainsKey(crAcc) ? pri[crAcc] : 0m) - amount;
                if (isRange)
                    cr[crAcc] = (cr.ContainsKey(crAcc) ? cr[crAcc] : 0m) + amount;
                if (isCur)
                    cur[crAcc] = (cur.ContainsKey(crAcc) ? cur[crAcc] : 0m) - amount;
            }
        }

        var accountMap = allAccounts.ToDictionary(x => x.Id, x => x, StringComparer.OrdinalIgnoreCase);

        string GetTitle(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return string.Empty;
            return accountMap.ContainsKey(id) ? accountMap[id].Title : string.Empty;
        }

        string? GetParent(string? id)
        {
            if (string.IsNullOrWhiteSpace(id) || !accountMap.ContainsKey(id))
                return null;
            return accountMap[id].ParentId;
        }

        var result = new List<TrialBalanceLineResponse>();
        foreach (var a in detailAccounts)
        {
            result.Add(new TrialBalanceLineResponse
            {
                Lvl1 = GetTitle(GetParent(GetParent(GetParent(GetParent(a.Id))))),
                Lvl2 = GetTitle(GetParent(GetParent(GetParent(a.Id)))),
                Lvl3 = GetTitle(GetParent(GetParent(a.Id))),
                Lvl4 = GetTitle(GetParent(a.Id)),
                Title = a.Title,
                PriBal = pri.ContainsKey(a.Id) ? pri[a.Id] : 0m,
                Dr = dr.ContainsKey(a.Id) ? dr[a.Id] : 0m,
                Cr = cr.ContainsKey(a.Id) ? cr[a.Id] : 0m,
                CurBal = cur.ContainsKey(a.Id) ? cur[a.Id] : 0m
            });
        }

        return result
            .OrderBy(x => x.Lvl4)
            .ThenBy(x => x.Title)
            .ToList();
    }

    public async Task<byte[]> GetTrialBalancePdfAsync(TrialBalanceFilter filter, CancellationToken cancellationToken)
    {
        var rawLines = await GetTrialBalanceAsync(filter, cancellationToken);

        var companyName = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .Select(x => x.CompanyName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Retail Suite Enterprise";

        var items = rawLines.Select(x => new TrialBalanceReportItem
        {
            AccountCode = x.Lvl4 ?? string.Empty,
            AccountTitle = x.Title,
            Level1 = x.Lvl1 ?? string.Empty,
            Level2 = x.Lvl2 ?? string.Empty,
            OpeningBalance = x.PriBal,
            Debit = x.Dr,
            Credit = x.Cr,
            ClosingBalance = x.CurBal
        }).ToList();

        var header = new TrialBalanceHeader
        {
            CompanyName = companyName,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            TotalAccounts = items.Count,
            TotalOpeningBalance = items.Sum(x => x.OpeningBalance),
            TotalDebit = items.Sum(x => x.Debit),
            TotalCredit = items.Sum(x => x.Credit),
            TotalClosingDebit = items.Sum(x => x.ClosingDebit),
            TotalClosingCredit = items.Sum(x => x.ClosingCredit),
            GeneratedAt = DateTime.Now
        };

        var document = new TrialBalanceDocument(header, items);
        return document.GeneratePdf();
    }

    public async Task<List<StockLedgerLineResponse>> GetStockLedgerAsync(StockLedgerFilter filter, CancellationToken cancellationToken)
    {
        if (_currentTenant.HasVariablePackFeature)
            return await GetWandaStockLedgerAsync(filter, cancellationToken);

        if (string.IsNullOrWhiteSpace(filter.FkItem))
            throw new BadRequestException("Item is required.");
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        await _fifoCostingService.FlushDirtyItemsAsync(new[] { filter.FkItem }, cancellationToken);

        var itemInfo = await _itemDetailRepository.GetAll()
            .AsNoTracking()
            .Include(x => x.PrimaryUnit)
            .Include(x => x.SecondaryUnit)
            .Include(x => x.DefaultUnit)
            .FirstOrDefaultAsync(x => x.Id == filter.FkItem, cancellationToken);

        var effectiveDefaultUnitId = !string.IsNullOrWhiteSpace(itemInfo?.DefaultUnitId)
            ? itemInfo.DefaultUnitId
            : (!string.IsNullOrWhiteSpace(itemInfo?.SecondaryUnitId) ? itemInfo.SecondaryUnitId : itemInfo?.PrimaryUnitId);
        var isSecDefault = !string.IsNullOrWhiteSpace(itemInfo?.SecondaryUnitId)
            && string.Equals(effectiveDefaultUnitId, itemInfo.SecondaryUnitId, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(itemInfo.SecondaryUnitId, itemInfo?.PrimaryUnitId, StringComparison.OrdinalIgnoreCase);
        var defaultUnitTitle = isSecDefault
            ? (itemInfo?.DefaultUnit?.ShortTitle ?? itemInfo?.DefaultUnit?.Title ?? itemInfo?.SecondaryUnit?.ShortTitle ?? itemInfo?.SecondaryUnit?.Title ?? effectiveDefaultUnitId)
            : (itemInfo?.DefaultUnit?.ShortTitle ?? itemInfo?.DefaultUnit?.Title ?? itemInfo?.PrimaryUnit?.ShortTitle ?? itemInfo?.PrimaryUnit?.Title ?? effectiveDefaultUnitId);
        var packFactor = itemInfo?.QtyInPack > 0 ? itemInfo.QtyInPack.Value : 1m;

        var openingStockPri = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.ItemId == filter.FkItem && x.VDate < filter.FromDate)
            .OrderByDescending(x => x.VDate)
            .ThenByDescending(x => x.TranType == "in" ? 0 : 1)
            .ThenByDescending(x => x.VTime)
            .ThenByDescending(x => x.Id)
            .Select(x => (decimal?)x.RunningQtyBalance)
            .FirstOrDefaultAsync(cancellationToken) ?? 0m;

        var openingSecStock = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.ItemId == filter.FkItem && (x.VType == "Op" || x.VDate < filter.FromDate))
            .Select(x => (x.SecQtyIn ?? 0) - (x.SecQtyOut ?? 0))
            .SumAsync(cancellationToken);

        // For normal tenants: Primary and Secondary quantities are additive (e.g. cartons + loose pieces).
        // Convert and sum up both into the default unit.
        var openingStock = isSecDefault
            ? (openingSecStock + (packFactor > 0 ? (openingStockPri / packFactor) : openingStockPri))
            : (openingStockPri + (openingSecStock * (packFactor > 1 ? packFactor : 1m)));

        var rawMovements = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.ItemId == filter.FkItem
                && x.VType != "Op"
                && x.VDate >= filter.FromDate
                && x.VDate <= filter.ToDate)
            .Select(x => new
            {
                Vdate = x.VDate,
                Vno = x.VType + "-" + x.VNo,
                x.Seq,
                Particular = x.Account != null ? x.Account.Title : string.Empty,
                QtyIn = x.QtyIn,
                QtyOut = x.QtyOut,
                Rate = x.Rate,
                Amount = x.Amount,
                TranType = x.TranType,
                CostPrice = x.CostPrice,
                CostAmount = x.CostAmount,
                SecUnit = x.SecUnit != null ? x.SecUnit.Title : x.SecUnitId,
                SecQtyIn = x.SecQtyIn ?? 0,
                SecQtyOut = x.SecQtyOut ?? 0
            })
            .OrderBy(x => x.Vdate)
            .ThenBy(x => x.TranType == "in" ? 0 : 1)
            .ThenBy(x => x.Vno)
            .ThenBy(x => x.Seq)
            .ToListAsync(cancellationToken);

        var movement = rawMovements.Select(x =>
        {
            decimal? costPrice = null;
            decimal? costAmount = null;

            // Normal tenant: sum primary and secondary converted to default unit
            decimal lineQtyIn = isSecDefault
                ? (x.SecQtyIn + (packFactor > 0 ? (x.QtyIn / packFactor) : x.QtyIn))
                : (x.QtyIn + (x.SecQtyIn * (packFactor > 1 ? packFactor : 1m)));
            decimal lineQtyOut = isSecDefault
                ? (x.SecQtyOut + (packFactor > 0 ? (x.QtyOut / packFactor) : x.QtyOut))
                : (x.QtyOut + (x.SecQtyOut * (packFactor > 1 ? packFactor : 1m)));

            decimal? lineRate = null;
            if (x.Rate != 0)
            {
                if (isSecDefault)
                {
                    lineRate = lineQtyIn > 0 && x.Amount != 0
                        ? Math.Round(x.Amount / lineQtyIn, 4)
                        : (lineQtyOut > 0 && x.Amount != 0 ? Math.Round(x.Amount / lineQtyOut, 4) : Math.Round(x.Rate * packFactor, 4));
                }
                else
                {
                    lineRate = x.Rate;
                }
            }
            else
            {
                lineRate = 0m;
            }

            if (filter.ShowCostPrice)
            {
                if (x.QtyIn > 0 || x.TranType == "in")
                {
                    costAmount = x.Amount != 0 ? x.Amount : (x.QtyIn * x.Rate);
                    costPrice = lineQtyIn > 0 && costAmount.HasValue
                        ? Math.Round(costAmount.Value / lineQtyIn, 4)
                        : (isSecDefault ? Math.Round(x.Rate * packFactor, 4) : x.Rate);
                }
                else
                {
                    costAmount = x.CostAmount ?? ((x.CostPrice ?? 0m) * x.QtyOut);
                    costPrice = lineQtyOut > 0 && costAmount.HasValue
                        ? Math.Round(costAmount.Value / lineQtyOut, 4)
                        : (isSecDefault ? Math.Round((x.CostPrice ?? 0m) * packFactor, 4) : (x.CostPrice ?? 0m));
                }
            }

            return new StockLedgerLineResponse
            {
                Vdate = x.Vdate,
                Vno = x.Vno,
                Particular = x.Particular,
                QtyIn = lineQtyIn,
                QtyOut = lineQtyOut,
                Rate = lineRate,
                CostPrice = costPrice,
                CostAmount = costAmount,
                SecUnit = x.SecUnit,
                SecQtyIn = x.SecQtyIn,
                SecQtyOut = x.SecQtyOut,
                PrimaryUnit = defaultUnitTitle
            };
        }).ToList();

        var result = new List<StockLedgerLineResponse>
        {
            new StockLedgerLineResponse
            {
                Vdate = filter.FromDate.AddDays(-1),
                Vno = null,
                Particular = "Openning Stock",
                QtyIn = openingStock >= 0 ? openingStock : 0m,
                QtyOut = openingStock < 0 ? -openingStock : 0m,
                Rate = null,
                CostPrice = null,
                CostAmount = null,
                SecQtyIn = openingSecStock >= 0 ? openingSecStock : 0m,
                SecQtyOut = openingSecStock < 0 ? -openingSecStock : 0m,
                PrimaryUnit = defaultUnitTitle
            }
        };

        result.AddRange(movement);

        decimal runningBal = 0m;
        decimal runningSecBal = 0m;
        foreach (var line in result)
        {
            runningBal += (line.QtyIn - line.QtyOut);
            runningSecBal += (line.SecQtyIn - line.SecQtyOut);
            line.SecQtyBal = runningSecBal;
            line.QtyInDisplay = line.QtyIn > 0 ? FormatDefaultUnitQty(line.QtyIn, defaultUnitTitle) : null;
            line.QtyOutDisplay = line.QtyOut > 0 ? FormatDefaultUnitQty(line.QtyOut, defaultUnitTitle) : null;
            line.BalanceDisplay = FormatDefaultUnitQty(runningBal, defaultUnitTitle);
        }

        return result;
    }

    public async Task<byte[]> GetStockLedgerPdfAsync(StockLedgerFilter filter, CancellationToken cancellationToken)
    {
        if (_currentTenant.HasVariablePackFeature)
            return await GetWandaStockLedgerPdfAsync(filter, cancellationToken);

        var rawLines = await GetStockLedgerAsync(filter, cancellationToken);

        var itemEntity = await _itemDetailRepository.GetAll()
            .AsNoTracking()
            .Include(x => x.PrimaryUnit)
            .Include(x => x.DefaultUnit)
            .FirstOrDefaultAsync(x => x.Id == filter.FkItem, cancellationToken);
        var primaryUnitId = itemEntity?.PrimaryUnitId ?? itemEntity?.DefaultUnitId;
        var fallbackUnitTitle = itemEntity?.PrimaryUnit?.ShortTitle ?? itemEntity?.PrimaryUnit?.Title ?? itemEntity?.DefaultUnit?.ShortTitle ?? itemEntity?.DefaultUnit?.Title;
        var itemAdditionalUnits = itemEntity?.AdditionalUnits;

        var subUnits = (string.IsNullOrWhiteSpace(itemAdditionalUnits) && !string.IsNullOrWhiteSpace(primaryUnitId))
            ? await _unitRepository.GetAll()
                .AsNoTracking()
                .Where(u => u.ParentUnitId == primaryUnitId && u.ConversionRatio > 1m)
                .ToListAsync(cancellationToken)
            : new List<Unit>();

        var companyName = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .Select(x => x.CompanyName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Retail Suite Enterprise";

        var item = itemEntity?.Title ?? await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.ItemId == filter.FkItem && x.Item != null)
            .Select(x => x.Item!.Title)
            .FirstOrDefaultAsync(cancellationToken) ?? filter.FkItem;

        decimal runningBalance = 0m;
        var items = new List<StockLedgerReportItem>();
        for (int i = 0; i < rawLines.Count; i++)
        {
            var line = rawLines[i];
            runningBalance += (line.QtyIn - line.QtyOut);

            items.Add(new StockLedgerReportItem
            {
                Date = line.Vdate,
                VoucherNo = line.Vno ?? "-",
                Particular = line.Particular,
                Rate = line.Rate,
                CostPrice = line.CostPrice,
                CostAmount = line.CostAmount,
                QtyIn = line.QtyIn,
                QtyOut = line.QtyOut,
                Balance = runningBalance,
                QtyInDisplay = line.QtyInDisplay,
                QtyOutDisplay = line.QtyOutDisplay,
                BalanceDisplay = line.BalanceDisplay
            });
        }

        decimal openingBal = items.Count > 0 && items[0].VoucherNo == "-" ? (items[0].QtyIn - items[0].QtyOut) : 0m;
        decimal totalIn = items.Where(x => x.VoucherNo != "-").Sum(x => x.QtyIn);
        decimal totalOut = items.Where(x => x.VoucherNo != "-").Sum(x => x.QtyOut);

        var header = new StockLedgerHeader
        {
            CompanyName = companyName,
            ItemId = filter.FkItem,
            ItemTitle = item,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            OpeningBalance = openingBal,
            TotalIn = totalIn,
            TotalOut = totalOut,
            ClosingBalance = runningBalance,
            OpeningBalanceDisplay = ItemUnitDisplayHelper.FormatQtyWithUnitText(openingBal, primaryUnitId, fallbackUnitTitle, itemAdditionalUnits, subUnits),
            TotalInDisplay = ItemUnitDisplayHelper.FormatQtyWithUnitText(totalIn, primaryUnitId, fallbackUnitTitle, itemAdditionalUnits, subUnits),
            TotalOutDisplay = ItemUnitDisplayHelper.FormatQtyWithUnitText(totalOut, primaryUnitId, fallbackUnitTitle, itemAdditionalUnits, subUnits),
            ClosingBalanceDisplay = ItemUnitDisplayHelper.FormatQtyWithUnitText(runningBalance, primaryUnitId, fallbackUnitTitle, itemAdditionalUnits, subUnits),
            ShowCostPrice = filter.ShowCostPrice,
            GeneratedAt = DateTime.Now,
            BaseUrl = filter.BaseUrl
        };

        var document = new StockLedgerDocument(header, items);
        return document.GeneratePdf();
    }

    public async Task<List<StockBalanceLineResponse>> GetStockBalanceAsync(StockBalanceFilter filter, CancellationToken cancellationToken)
    {
        if (_currentTenant.HasVariablePackFeature)
            return await GetWandaStockBalanceAsync(filter, cancellationToken);

        if (filter.FromDate == default && filter.ToDate == default)
        {
            filter.FromDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(-1));
            filter.ToDate = DateOnly.FromDateTime(DateTime.Today);
        }
        else if (filter.FromDate == default)
        {
            filter.FromDate = filter.ToDate.AddMonths(-1);
        }
        else if (filter.ToDate == default)
        {
            filter.ToDate = DateOnly.FromDateTime(DateTime.Today);
        }

        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var dirtyBalanceItemIds = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate <= filter.ToDate && !string.IsNullOrWhiteSpace(x.ItemId))
            .Where(x => x.Item != null && x.Item.ItemType != ItemType.Service && x.Item.FifoRebuildFromDate != null)
            .Where(x => string.IsNullOrWhiteSpace(filter.Catagory) || (x.Item != null && x.Item.ItemCategoryId == filter.Catagory))
            .Select(x => x.ItemId!)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (dirtyBalanceItemIds.Count > 0)
        {
            await _fifoCostingService.FlushDirtyItemsAsync(dirtyBalanceItemIds, cancellationToken);
        }

        var rows = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate <= filter.ToDate && !string.IsNullOrWhiteSpace(x.ItemId))
            .Where(x => x.Item != null && x.Item.ItemType != ItemType.Service)
            .Where(x => string.IsNullOrWhiteSpace(filter.Catagory) || (x.Item != null && x.Item.ItemCategoryId == filter.Catagory))
            .Select(x => new
            {
                x.ItemId,
                Item = x.Item != null ? x.Item.Title : string.Empty,
                RawPrimaryUnitId = x.Item != null ? x.Item.PrimaryUnitId : null,
                SecondaryUnitId = x.Item != null ? x.Item.SecondaryUnitId : null,
                DefaultUnitId = x.Item != null ? x.Item.DefaultUnitId : null,
                QtyInPack = x.Item != null ? x.Item.QtyInPack : null,
                LowStockAlert = x.Item != null ? x.Item.LowStockAlert : null,
                LowStockQty = x.Item != null ? x.Item.LowStockQty : null,
                PrimaryUnitTitle = x.Item != null && x.Item.PrimaryUnit != null ? (x.Item.PrimaryUnit.ShortTitle ?? x.Item.PrimaryUnit.Title) : null,
                DefaultUnitTitle = x.Item != null && x.Item.DefaultUnit != null ? (x.Item.DefaultUnit.ShortTitle ?? x.Item.DefaultUnit.Title) : null,
                SecondaryUnitTitle = x.Item != null && x.Item.SecondaryUnit != null ? (x.Item.SecondaryUnit.ShortTitle ?? x.Item.SecondaryUnit.Title) : null,
                SecUnit = x.Item != null ? (x.Item.SecondaryUnit != null ? x.Item.SecondaryUnit.Title : x.Item.SecondaryUnitId) : string.Empty,
                x.VDate,
                x.VTime,
                x.VType,
                x.TranType,
                x.QtyIn,
                x.QtyOut,
                SecQtyIn = x.SecQtyIn ?? 0,
                SecQtyOut = x.SecQtyOut ?? 0,
                x.Rate,
                x.RemainingQty,
                x.Id
            })
            .ToListAsync(cancellationToken);

        var data = rows
            .GroupBy(x => new
            {
                x.ItemId,
                x.Item,
                x.RawPrimaryUnitId,
                x.SecondaryUnitId,
                x.DefaultUnitId,
                x.QtyInPack,
                x.PrimaryUnitTitle,
                x.DefaultUnitTitle,
                x.SecondaryUnitTitle,
                x.SecUnit,
                x.LowStockAlert,
                x.LowStockQty
            })
            .Select(g =>
            {
                var packFactor = g.Key.QtyInPack > 0 ? g.Key.QtyInPack.Value : 1m;
                var effectiveDefaultUnitId = !string.IsNullOrWhiteSpace(g.Key.DefaultUnitId)
                    ? g.Key.DefaultUnitId
                    : (!string.IsNullOrWhiteSpace(g.Key.SecondaryUnitId) ? g.Key.SecondaryUnitId : g.Key.RawPrimaryUnitId);
                var isSecDefault = !string.IsNullOrWhiteSpace(g.Key.SecondaryUnitId)
                    && string.Equals(effectiveDefaultUnitId, g.Key.SecondaryUnitId, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(g.Key.SecondaryUnitId, g.Key.RawPrimaryUnitId, StringComparison.OrdinalIgnoreCase);
                var defaultUnitTitle = isSecDefault
                    ? (g.Key.DefaultUnitTitle ?? g.Key.SecondaryUnitTitle ?? effectiveDefaultUnitId ?? string.Empty)
                    : (g.Key.DefaultUnitTitle ?? g.Key.PrimaryUnitTitle ?? effectiveDefaultUnitId ?? string.Empty);

                var priQtyRaw = g.Where(x => x.VDate < filter.FromDate || (x.VType == "Op" && x.VDate == filter.FromDate))
                    .Sum(x => x.QtyIn - x.QtyOut);
                var secPriQtyRaw = g.Where(x => x.VDate < filter.FromDate || (x.VType == "Op" && x.VDate == filter.FromDate))
                    .Sum(x => x.SecQtyIn - x.SecQtyOut);

                var rawQtyIn = g.Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate && x.VType != "Op")
                    .Sum(x => x.QtyIn);
                var secQtyInRaw = g.Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate && x.VType != "Op")
                    .Sum(x => x.SecQtyIn);

                var rawQtyOut = g.Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate && x.VType != "Op")
                    .Sum(x => x.QtyOut);
                var secQtyOutRaw = g.Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate && x.VType != "Op")
                    .Sum(x => x.SecQtyOut);

                // Normal tenant: sum up primary and secondary into default unit
                decimal priQty;
                decimal qtyIn;
                decimal qtyOut;

                if (isSecDefault)
                {
                    priQty = secPriQtyRaw + (packFactor > 0 ? (priQtyRaw / packFactor) : priQtyRaw);
                    qtyIn = secQtyInRaw + (packFactor > 0 ? (rawQtyIn / packFactor) : rawQtyIn);
                    qtyOut = secQtyOutRaw + (packFactor > 0 ? (rawQtyOut / packFactor) : rawQtyOut);
                }
                else
                {
                    priQty = priQtyRaw + (secPriQtyRaw * (packFactor > 1 ? packFactor : 1m));
                    qtyIn = rawQtyIn + (secQtyInRaw * (packFactor > 1 ? packFactor : 1m));
                    qtyOut = rawQtyOut + (secQtyOutRaw * (packFactor > 1 ? packFactor : 1m));
                }

                var qty = qtyIn - qtyOut;
                var qtyBal = priQty + qtyIn - qtyOut;

                var fifoStockValue = g
                    .Where(x => string.Equals(x.TranType, "in", StringComparison.OrdinalIgnoreCase) && x.RemainingQty > 0)
                    .Sum(x => x.RemainingQty * x.Rate);
                var rate = qtyBal > 0 ? Math.Round(fifoStockValue / qtyBal, 4) : 0m;
                if (rate == 0m)
                {
                    var latestIn = g.Where(x => string.Equals(x.TranType, "in", StringComparison.OrdinalIgnoreCase)).OrderByDescending(x => x.VDate).ThenByDescending(x => x.Id).FirstOrDefault();
                    if (latestIn != null)
                    {
                        rate = isSecDefault ? Math.Round(latestIn.Rate * packFactor, 4) : latestIn.Rate;
                    }
                }

                var status = qtyBal <= 0
                    ? "Out of Stock"
                    : (g.Key.LowStockAlert == true && g.Key.LowStockQty.HasValue && qtyBal <= g.Key.LowStockQty.Value ? "Low Stock" : "In Stock");

                return new StockBalanceLineResponse
                {
                    ItemId = g.Key.ItemId,
                    Item = g.Key.Item,
                    Unit = defaultUnitTitle,
                    PriQty = priQty,
                    Qty = qty,
                    QtyIn = qtyIn,
                    QtyOut = qtyOut,
                    QtyBal = qtyBal,
                    Rate = rate,
                    SecUnit = g.Key.SecUnit,
                    SecPriQty = secPriQtyRaw,
                    SecQtyIn = secQtyInRaw,
                    SecQtyOut = secQtyOutRaw,
                    SecQtyBal = secPriQtyRaw + secQtyInRaw - secQtyOutRaw,
                    PriQtyDisplay = FormatDefaultUnitQty(priQty, defaultUnitTitle),
                    QtyInDisplay = qtyIn > 0 ? FormatDefaultUnitQty(qtyIn, defaultUnitTitle) : null,
                    QtyOutDisplay = qtyOut > 0 ? FormatDefaultUnitQty(qtyOut, defaultUnitTitle) : null,
                    QtyBalDisplay = FormatDefaultUnitQty(qtyBal, defaultUnitTitle),
                    LowStockAlert = g.Key.LowStockAlert,
                    LowStockQty = g.Key.LowStockQty,
                    Status = status
                };
            })
            .Where(x => x.QtyBal != 0 || x.SecQtyBal != 0)
            .ToList();

        var mode = (filter.Filter ?? "All").Trim();
        if (mode.Equals("Equal", StringComparison.OrdinalIgnoreCase) || mode == "= 0")
            data = data.Where(x => x.QtyBal == filter.Qty).ToList();
        else if (mode.Equals("Greater", StringComparison.OrdinalIgnoreCase) || mode == "> 0")
            data = data.Where(x => x.QtyBal > (mode == "> 0" ? 0 : filter.Qty)).ToList();
        else if (mode.Equals("Less", StringComparison.OrdinalIgnoreCase) || mode == "< 0")
            data = data.Where(x => x.QtyBal < (mode == "< 0" ? 0 : filter.Qty)).ToList();
        else if (mode.Equals("LowStock", StringComparison.OrdinalIgnoreCase) || mode.Equals("Low Stock", StringComparison.OrdinalIgnoreCase))
            data = data.Where(x => x.Status == "Low Stock").ToList();

        return data
            .OrderBy(x => x.Item)
            .ToList();
    }

    public async Task<byte[]> GetStockBalancePdfAsync(StockBalanceFilter filter, CancellationToken cancellationToken)
    {
        if (_currentTenant.HasVariablePackFeature)
            return await GetWandaStockBalancePdfAsync(filter, cancellationToken);

        var rawLines = await GetStockBalanceAsync(filter, cancellationToken);

        var companyName = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .Select(x => x.CompanyName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Retail Suite Enterprise";

        string categoryName = "All Categories";
        if (!string.IsNullOrWhiteSpace(filter.Catagory))
        {
            categoryName = filter.Catagory;
        }

        var items = new List<StockBalanceReportItem>();
        int index = 1;
        foreach (var line in rawLines)
        {
            items.Add(new StockBalanceReportItem
            {
                Index = index++,
                ItemName = line.Item,
                Unit = line.Unit,
                OpeningQty = line.PriQty,
                QtyIn = line.QtyIn,
                QtyOut = line.QtyOut,
                ClosingQty = line.QtyBal,
                OpeningQtyDisplay = line.PriQtyDisplay,
                QtyInDisplay = line.QtyInDisplay,
                QtyOutDisplay = line.QtyOutDisplay,
                ClosingQtyDisplay = line.QtyBalDisplay,
                Rate = line.Rate,
                LowStockAlert = line.LowStockAlert,
                LowStockQty = line.LowStockQty,
                Status = line.Status
            });
        }

        var header = new StockBalanceHeader
        {
            CompanyName = companyName,
            CategoryName = categoryName,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            TotalItems = items.Count,
            TotalOpeningQty = items.Sum(x => x.OpeningQty),
            TotalQtyIn = items.Sum(x => x.QtyIn),
            TotalQtyOut = items.Sum(x => x.QtyOut),
            TotalClosingQty = items.Sum(x => x.ClosingQty),
            TotalStockValue = items.Sum(x => x.TotalValue),
            GeneratedAt = DateTime.Now
        };

        var document = new StockBalanceDocument(header, items, filter.ShowStockValue);
        return document.GeneratePdf();
    }

    public async Task<List<BalanceSheetLineResponse>> GetBalanceSheetAsync(BalanceSheetFilter filter, CancellationToken cancellationToken)
    {
        var allAccounts = await _chartOfAccountRepository.GetAll()
            .AsNoTracking()
            .Select(x => new { x.Id, x.Title, x.ParentId, x.AccLevel })
            .ToListAsync(cancellationToken);

        var detailAccounts = allAccounts
            .Where(x => x.AccLevel == 5)
            .ToList();

        if (detailAccounts.Count == 0)
            return new List<BalanceSheetLineResponse>();

        var accountIds = detailAccounts.Select(x => x.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var gl = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x =>
                (accountIds.Contains(x.DrAccountId!) || accountIds.Contains(x.CrAccountId!))
                && (x.VType == "Op" || x.VDate <= filter.ToDate))
            .Select(x => new
            {
                x.Amount,
                x.DrAccountId,
                x.CrAccountId
            })
            .ToListAsync(cancellationToken);

        var curBal = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < gl.Count; i++)
        {
            var e = gl[i];
            var drAcc = e.DrAccountId;
            var crAcc = e.CrAccountId;
            var amount = e.Amount;

            if (!string.IsNullOrWhiteSpace(drAcc) && accountIds.Contains(drAcc))
                curBal[drAcc] = (curBal.ContainsKey(drAcc) ? curBal[drAcc] : 0m) + amount;

            if (!string.IsNullOrWhiteSpace(crAcc) && accountIds.Contains(crAcc))
                curBal[crAcc] = (curBal.ContainsKey(crAcc) ? curBal[crAcc] : 0m) - amount;
        }

        var accountMap = allAccounts.ToDictionary(x => x.Id, x => x, StringComparer.OrdinalIgnoreCase);

        string? GetParent(string? id)
        {
            if (string.IsNullOrWhiteSpace(id) || !accountMap.ContainsKey(id))
                return null;
            return accountMap[id].ParentId;
        }

        string GetTitle(string? id)
        {
            if (string.IsNullOrWhiteSpace(id) || !accountMap.ContainsKey(id))
                return string.Empty;
            return accountMap[id].Title;
        }

        var grouped = detailAccounts
            .Select(a => new
            {
                Lvl5Id = a.Id,
                Lvl4Id = GetParent(a.Id),
                Lvl3Id = GetParent(GetParent(a.Id)),
                Lvl2Id = GetParent(GetParent(GetParent(a.Id))),
                Lvl1Id = GetParent(GetParent(GetParent(GetParent(a.Id)))),
                Balance = curBal.ContainsKey(a.Id) ? curBal[a.Id] : 0m
            })
            .Where(x => x.Balance != 0m)
            .Where(x => x.Lvl1Id == ChartOfAccountConstants.RootIds.Assets
                     || x.Lvl1Id == ChartOfAccountConstants.RootIds.Liabilities
                     || x.Lvl1Id == ChartOfAccountConstants.RootIds.Capital)
            .GroupBy(x => new { x.Lvl1Id, x.Lvl2Id, x.Lvl3Id, x.Lvl4Id })
            .Select(g => new BalanceSheetLineResponse
            {
                Lvl1 = GetTitle(g.Key.Lvl1Id),
                Lvl2 = GetTitle(g.Key.Lvl2Id),
                Lvl3 = GetTitle(g.Key.Lvl3Id),
                Lvl4 = GetTitle(g.Key.Lvl4Id),
                Title = GetTitle(g.Key.Lvl4Id),
                PriBal = 0m,
                DrCr = g.Sum(x => x.Balance),
                CurBal = g.Sum(x => x.Balance)
            })
            .OrderBy(x => x.Lvl1)
            .ThenBy(x => x.Lvl2)
            .ThenBy(x => x.Lvl3)
            .ThenBy(x => x.Lvl4)
            .ToList();

        // Compute unclosed current-period Net Profit / (Loss) from temporary (Income 003 + Expenses 004) accounts
        // On a closed date, CL entries have already zeroed 003 & 004 into Equity, so this sum is 0.00.
        // On an open (mid-period) date, this ensures the Balance Sheet satisfies Assets == Liabilities + Equity.
        var unclosedNetIncomeDrCr = detailAccounts
            .Where(a =>
            {
                var rootId = GetParent(GetParent(GetParent(GetParent(a.Id))));
                return rootId == ChartOfAccountConstants.RootIds.Income
                    || rootId == ChartOfAccountConstants.RootIds.Expenses;
            })
            .Sum(a => curBal.ContainsKey(a.Id) ? curBal[a.Id] : 0m);

        if (Math.Abs(unclosedNetIncomeDrCr) >= 0.01m)
        {
            grouped.Add(new BalanceSheetLineResponse
            {
                Lvl1 = GetTitle(ChartOfAccountConstants.RootIds.Capital),
                Lvl2 = "CAPITAL",
                Lvl3 = "UNCLOSED EARNINGS",
                Lvl4 = "Current Period Net Profit / (Loss)",
                Title = "Current Period Net Profit / (Loss) (Unclosed)",
                PriBal = 0m,
                DrCr = unclosedNetIncomeDrCr,
                CurBal = unclosedNetIncomeDrCr
            });
        }

        return grouped;
    }

    public async Task<byte[]> GetBalanceSheetPdfAsync(BalanceSheetFilter filter, CancellationToken cancellationToken)
    {
        var rawLines = await GetBalanceSheetAsync(filter, cancellationToken);

        var companyName = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .Select(x => x.CompanyName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Retail Suite Enterprise";

        var assetItems = new List<BalanceSheetReportItem>();
        var liabilityItems = new List<BalanceSheetReportItem>();
        var equityItems = new List<BalanceSheetReportItem>();

        foreach (var line in rawLines)
        {
            var item = new BalanceSheetReportItem
            {
                Level1 = line.Lvl1 ?? string.Empty,
                Level2 = line.Lvl2 ?? string.Empty,
                Level3 = line.Lvl3 ?? string.Empty,
                Level4 = line.Lvl4 ?? string.Empty,
                Title = line.Title,
                RawBalance = line.CurBal,
                Amount = Math.Abs(line.CurBal)
            };

            if (line.Lvl1.Contains("Asset", StringComparison.OrdinalIgnoreCase))
                assetItems.Add(item);
            else if (line.Lvl1.Contains("Liabilit", StringComparison.OrdinalIgnoreCase))
                liabilityItems.Add(item);
            else
                equityItems.Add(item);
        }

        var totalAssets = assetItems.Sum(x => x.Amount);
        var totalLiab = liabilityItems.Sum(x => x.Amount);
        var totalEq = equityItems.Sum(x => x.Amount);

        var header = new BalanceSheetHeader
        {
            CompanyName = companyName,
            AsOnDate = filter.ToDate,
            TotalAssets = totalAssets,
            TotalLiabilities = totalLiab,
            TotalEquity = totalEq,
            GeneratedAt = DateTime.Now
        };

        var document = new BalanceSheetDocument(header, assetItems, liabilityItems, equityItems);
        return document.GeneratePdf();
    }

    public async Task<List<IncomeSummaryLineResponse>> GetIncomeSummaryAsync(IncomeSummaryFilter filter, CancellationToken cancellationToken)
    {
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var allAccounts = await _chartOfAccountRepository.GetAll()
            .AsNoTracking()
            .Select(x => new { x.Id, x.Title, x.ParentId, x.AccLevel })
            .ToListAsync(cancellationToken);

        var accountMap = allAccounts.ToDictionary(x => x.Id, x => x, StringComparer.OrdinalIgnoreCase);

        string? GetParent(string? id)
        {
            if (string.IsNullOrWhiteSpace(id) || !accountMap.ContainsKey(id))
                return null;
            return accountMap[id].ParentId;
        }

        var glRows = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate && x.VType != "CL")
            .Select(x => new { x.Amount, x.DrAccountId, x.CrAccountId })
            .ToListAsync(cancellationToken);

        var drMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var crMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < glRows.Count; i++)
        {
            var row = glRows[i];
            if (!string.IsNullOrWhiteSpace(row.DrAccountId))
                drMap[row.DrAccountId] = (drMap.ContainsKey(row.DrAccountId) ? drMap[row.DrAccountId] : 0m) + row.Amount;

            if (!string.IsNullOrWhiteSpace(row.CrAccountId))
                crMap[row.CrAccountId] = (crMap.ContainsKey(row.CrAccountId) ? crMap[row.CrAccountId] : 0m) + row.Amount;
        }

        var detailAccounts = allAccounts.Where(x => x.AccLevel == 5).ToList();

        var salesRows = detailAccounts
            .Where(x => GetParent(GetParent(GetParent(GetParent(x.Id)))) == ChartOfAccountConstants.RootIds.Income)
            .Select(x =>
            {
                var dr = drMap.ContainsKey(x.Id) ? drMap[x.Id] : 0m;
                var cr = crMap.ContainsKey(x.Id) ? crMap[x.Id] : 0m;
                return new IncomeSummaryLineResponse
                {
                    VType = "Sales",
                    Title = x.Title,
                    Dr = dr,
                    Cr = cr,
                    Bal = dr - cr
                };
            })
            .Where(x => x.Bal != 0)
            .ToList();

        var purchaseAccount = detailAccounts
            .FirstOrDefault(x => string.Equals(x.Title, "Purchase", StringComparison.OrdinalIgnoreCase)
                          || string.Equals(x.Title, "PU", StringComparison.OrdinalIgnoreCase));

        // FIFO Opening Stock Value: accurate historical valuation as of (FromDate - 1 day)
        var openingStockValue = await GetFifoStockValuationAsync(filter.FromDate.AddDays(-1), cancellationToken);

        // FIFO Closing Stock Value: accurate valuation as of ToDate
        var closingStockValue = await GetFifoStockValuationAsync(filter.ToDate, cancellationToken);

        var purchaseDr = purchaseAccount != null && drMap.ContainsKey(purchaseAccount.Id) ? drMap[purchaseAccount.Id] : 0m;
        var purchaseCr = purchaseAccount != null && crMap.ContainsKey(purchaseAccount.Id) ? crMap[purchaseAccount.Id] : 0m;

        var cogsRows = new List<IncomeSummaryLineResponse>
        {
            new IncomeSummaryLineResponse { VType = "Cost of Goods Sold", Title = "Openning Stock", Dr = openingStockValue, Cr = 0m, Bal = openingStockValue },
            new IncomeSummaryLineResponse { VType = "Cost of Goods Sold", Title = "PURCHASE", Dr = purchaseDr, Cr = purchaseCr, Bal = purchaseDr - purchaseCr },
            new IncomeSummaryLineResponse { VType = "Cost of Goods Sold", Title = "Closing Stock", Dr = -closingStockValue, Cr = 0m, Bal = -closingStockValue }
        };

        var expenseRows = detailAccounts
            .Where(x => GetParent(GetParent(GetParent(GetParent(x.Id)))) == ChartOfAccountConstants.RootIds.Expenses)
            .Where(x => purchaseAccount == null || !string.Equals(x.Id, purchaseAccount.Id, StringComparison.OrdinalIgnoreCase))
            .Select(x =>
            {
                var dr = drMap.ContainsKey(x.Id) ? drMap[x.Id] : 0m;
                var cr = crMap.ContainsKey(x.Id) ? crMap[x.Id] : 0m;
                return new IncomeSummaryLineResponse
                {
                    VType = "Expenses",
                    Title = x.Title,
                    Dr = dr,
                    Cr = cr,
                    Bal = dr - cr
                };
            })
            .Where(x => x.Bal != 0)
            .ToList();

        var result = new List<IncomeSummaryLineResponse>();
        result.AddRange(salesRows);
        result.AddRange(cogsRows);
        result.AddRange(expenseRows);
        return result;
    }

    public async Task<byte[]> GetIncomeSummaryPdfAsync(IncomeSummaryFilter filter, CancellationToken cancellationToken)
    {
        var rawLines = await GetIncomeSummaryAsync(filter, cancellationToken);

        var companyName = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .Select(x => x.CompanyName)
            .FirstOrDefaultAsync(cancellationToken) ?? "Retail Suite Enterprise";

        var salesItems = new List<IncomeSummaryLineItem>();
        var cogsItems = new List<IncomeSummaryLineItem>();
        var expenseItems = new List<IncomeSummaryLineItem>();

        foreach (var line in rawLines)
        {
            var item = new IncomeSummaryLineItem
            {
                Category = line.VType,
                Title = line.Title,
                Debit = line.Dr,
                Credit = line.Cr,
                Amount = line.Bal
            };

            if (string.Equals(line.VType, "Sales", StringComparison.OrdinalIgnoreCase))
                salesItems.Add(item);
            else if (string.Equals(line.VType, "Cost of Goods Sold", StringComparison.OrdinalIgnoreCase))
                cogsItems.Add(item);
            else
                expenseItems.Add(item);
        }

        decimal totalSales = salesItems.Sum(x => Math.Abs(x.Amount));
        decimal totalCogs = cogsItems.Sum(x => x.Amount);
        decimal totalExpenses = expenseItems.Sum(x => Math.Abs(x.Amount));

        var header = new IncomeSummaryHeader
        {
            CompanyName = companyName,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            TotalSales = totalSales,
            TotalCogs = totalCogs,
            TotalExpenses = totalExpenses,
            GeneratedAt = DateTime.Now
        };

        var document = new IncomeSummaryDocument(header, salesItems, cogsItems, expenseItems);
        return document.GeneratePdf();
    }

    public async Task<CustomerBillResponse> GetCustomerBillAsync(CustomerBillFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.Account))
            throw new BadRequestException("Account is required.");

        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var unitMap = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => !string.IsNullOrWhiteSpace(x.UnitId))
            .Select(x => new { Code = x.UnitId!, Title = x.Unit != null ? (x.Unit.ShortTitle ?? x.Unit.Title) : x.UnitId! })
            .Distinct()
            .ToDictionaryAsync(x => x.Code, x => x.Title, cancellationToken);

        var rawSaleLines = await (
            from sd in _saleRepository.GetAll().AsNoTracking()
            join sm in _saleMasterRepository.GetAll().AsNoTracking()
                on new { sd.VType, sd.VNo } equals new { sm.VType, VNo = sm.VNo }
            where sm.AccountId == filter.Account
                  && sm.VDate >= filter.FromDate && sm.VDate <= filter.ToDate
            orderby sm.VDate, sd.VType, sd.VNo, sd.Seq
            select new
            {
                Date = sm.VDate,
                VNo = sd.VType + "-" + sd.VNo,
                Item = sd.Item != null ? sd.Item.Title : (sd.ItemId ?? string.Empty),
                UnitId = sd.UnitId ?? string.Empty,
                PrimaryUnitId = sd.Item != null ? (sd.Item.PrimaryUnitId ?? sd.UnitId) : sd.UnitId,
                AdditionalUnits = sd.Item != null ? sd.Item.AdditionalUnits : null,
                UnitTitle = sd.Unit != null ? (sd.Unit.ShortTitle ?? sd.Unit.Title) : (!string.IsNullOrWhiteSpace(sd.UnitId) && unitMap.ContainsKey(sd.UnitId) ? unitMap[sd.UnitId] : (sd.Item != null && sd.Item.DefaultUnit != null ? (sd.Item.DefaultUnit.ShortTitle ?? sd.Item.DefaultUnit.Title) : (sd.Item != null && sd.Item.PrimaryUnit != null ? (sd.Item.PrimaryUnit.ShortTitle ?? sd.Item.PrimaryUnit.Title) : (sd.UnitId ?? string.Empty)))),
                Qty = sd.Qty,
                Rate = sd.GrossRate,
                AddLess = 0m,
                Carriage = sd.Carriage,
                Amount = sd.Amount,
                Imei = sd.Imei,
                Imei2 = sd.Imei2,
                PtaStatus = sd.PtaStatus,
                WarrantyMonths = sd.WarrantyMonths,
                ConditionNote = sd.ConditionNote
            }).ToListAsync(cancellationToken);

        var rawSupplyLines = await (
            from ssd in _saleSupplyDetailRepository.GetAll().AsNoTracking()
            join ssm in _saleSupplyMasterRepository.GetAll().AsNoTracking()
                on new { ssd.VType, ssd.VNo } equals new { ssm.VType, VNo = ssm.VNo }
            where ssd.CustomerAccountId == filter.Account
                  && ssm.VDate >= filter.FromDate && ssm.VDate <= filter.ToDate
            orderby ssm.VDate, ssd.VType, ssd.VNo, ssd.Seq
            select new
            {
                Date = ssm.VDate,
                VNo = ssd.VType + "-" + ssd.VNo,
                Item = ssm.Item != null ? ssm.Item.Title : (ssm.ItemId ?? string.Empty),
                UnitId = ssd.UnitId ?? string.Empty,
                PrimaryUnitId = ssm.Item != null ? (ssm.Item.PrimaryUnitId ?? ssd.UnitId) : ssd.UnitId,
                AdditionalUnits = ssm.Item != null ? ssm.Item.AdditionalUnits : null,
                UnitTitle = ssd.Unit != null ? (ssd.Unit.ShortTitle ?? ssd.Unit.Title) : (!string.IsNullOrWhiteSpace(ssd.UnitId) && unitMap.ContainsKey(ssd.UnitId) ? unitMap[ssd.UnitId] : (ssm.Item != null && ssm.Item.DefaultUnit != null ? (ssm.Item.DefaultUnit.ShortTitle ?? ssm.Item.DefaultUnit.Title) : (ssm.Item != null && ssm.Item.PrimaryUnit != null ? (ssm.Item.PrimaryUnit.ShortTitle ?? ssm.Item.PrimaryUnit.Title) : (ssd.UnitId ?? string.Empty)))),
                Qty = ssd.Qty,
                Rate = ssd.GrossRate,
                AddLess = ssd.AddLess,
                Carriage = ssd.Carriage,
                Amount = ssd.Amount
            }).ToListAsync(cancellationToken);

        var primaryUnitIds = rawSaleLines
            .Where(x => string.IsNullOrWhiteSpace(x.AdditionalUnits) && !string.IsNullOrWhiteSpace(x.PrimaryUnitId))
            .Select(x => x.PrimaryUnitId!)
            .Concat(rawSupplyLines
                .Where(x => string.IsNullOrWhiteSpace(x.AdditionalUnits) && !string.IsNullOrWhiteSpace(x.PrimaryUnitId))
                .Select(x => x.PrimaryUnitId!))
            .Distinct()
            .ToList();

        var subUnits = primaryUnitIds.Count == 0
            ? new List<Unit>()
            : await _unitRepository.GetAll()
                .AsNoTracking()
                .Where(u => u.ParentUnitId != null && u.ConversionRatio > 1m && primaryUnitIds.Contains(u.ParentUnitId))
                .ToListAsync(cancellationToken);

        var saleLines = rawSaleLines.Select(x =>
        {
            var (displayQty, displayUnit, _) = ItemUnitDisplayHelper.FormatQty(
                x.Qty, x.PrimaryUnitId, x.UnitTitle, x.AdditionalUnits, subUnits);
            return new CustomerBillLineResponse
            {
                Date = x.Date,
                VNo = x.VNo,
                Item = x.Item,
                UnitId = x.UnitId,
                UnitTitle = displayUnit,
                Qty = displayQty,
                Rate = x.Rate,
                AddLess = x.AddLess,
                Carriage = x.Carriage,
                Amount = x.Amount,
                Imei = x.Imei,
                Imei2 = x.Imei2,
                PtaStatus = x.PtaStatus,
                WarrantyMonths = x.WarrantyMonths,
                ConditionNote = x.ConditionNote
            };
        }).ToList();

        var supplyLines = rawSupplyLines.Select(x =>
        {
            var (displayQty, displayUnit, _) = ItemUnitDisplayHelper.FormatQty(
                x.Qty, x.PrimaryUnitId, x.UnitTitle, x.AdditionalUnits, subUnits);
            return new CustomerBillLineResponse
            {
                Date = x.Date,
                VNo = x.VNo,
                Item = x.Item,
                UnitId = x.UnitId,
                UnitTitle = displayUnit,
                Qty = displayQty,
                Rate = x.Rate,
                AddLess = x.AddLess,
                Carriage = x.Carriage,
                Amount = x.Amount
            };
        }).ToList();

        bool useClearingDate = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase);

        var lines = saleLines
            .Concat(supplyLines)
            .OrderBy(x => x.Date)
            .ThenBy(x => x.VNo)
            .ToList();

        var previousBalance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                        && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) < filter.FromDate))
            .Select(x => (x.DrAccountId == filter.Account ? x.Amount : 0m) - (x.CrAccountId == filter.Account ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        var receipts = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.CrAccountId == filter.Account
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                        && (x.VType == "SL" || x.VType == "SP" || x.VType == "RV" || x.VType == "JV"))
            .SumAsync(x => x.Amount, cancellationToken);

        var refunds = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.DrAccountId == filter.Account
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                        && x.VType == "PV")
            .SumAsync(x => x.Amount, cancellationToken);

        var payment = receipts - refunds;

        var balance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                        && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate))
            .Select(x => (x.DrAccountId == filter.Account ? x.Amount : 0m) - (x.CrAccountId == filter.Account ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        decimal totalSales = lines.Sum(x => x.Amount);

        return new CustomerBillResponse
        {
            Lines = lines,
            Summary = new CustomerBillSummaryResponse
            {
                PreviousBalance = previousBalance,
                TotalSales = totalSales,
                Payment = payment,
                Balance = balance
            }
        };
    }

    public async Task<byte[]> GetCustomerBillPdfAsync(CustomerBillFilter filter, CancellationToken cancellationToken)
    {
        var billResponse = await GetCustomerBillAsync(filter, cancellationToken);

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var customer = await (from c in _chartOfAccountRepository.GetAll().AsNoTracking()
                              join cd in _customerDetailRepository.GetAll().AsNoTracking() on c.Id equals cd.Id into cdj
                              from cd in cdj.DefaultIfEmpty()
                              where c.Id == filter.Account
                              select new
                              {
                                  Title = c.Title,
                                  Phone = cd != null ? (cd.Phone1 ?? cd.SmsNumber) : null,
                                  Address = cd != null ? cd.Address : null
                              }).FirstOrDefaultAsync(cancellationToken);

        var settings = await _settingRepository.GetAll()
            .AsNoTracking()
            .Where(s => s.Key.StartsWith("Bill."))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        bool qrEnabled = filter.QrEnabled ?? (settings.TryGetValue("Bill.QrPayment.Enabled", out var qe) && string.Equals(qe, "true", StringComparison.OrdinalIgnoreCase));
        string qrTitle = settings.TryGetValue("Bill.QrPayment.AccountTitle", out var qt) ? (qt ?? string.Empty) : string.Empty;
        string qrAcc = settings.TryGetValue("Bill.QrPayment.AccountNumber", out var qa) ? (qa ?? string.Empty) : string.Empty;
        string qrBank = settings.TryGetValue("Bill.QrPayment.BankName", out var qb) ? (qb ?? string.Empty) : string.Empty;
        string thankYou = settings.TryGetValue("Bill.ThankYouMessage", out var ty) ? (ty ?? "Thank you for shopping with us!") : "Thank you for shopping with us!";

        var carriageSetting = await _settingRepository.GetAll()
            .AsNoTracking()
            .Where(s => s.Key == "Transaction.EnableCarriage")
            .Select(s => s.Value)
            .FirstOrDefaultAsync(cancellationToken);
        bool enableCarriage = string.Equals(carriageSetting, "true", StringComparison.OrdinalIgnoreCase);

        string defaultFormat = settings.TryGetValue("Bill.DefaultFormat", out var df) ? (df ?? "A4") : "A4";
        string targetLayout = !string.IsNullOrWhiteSpace(filter.Layout) ? filter.Layout : defaultFormat;
        var layout = targetLayout.IndexOf("Thermal", StringComparison.OrdinalIgnoreCase) >= 0
            ? CustomerBillPrintLayout.Thermal80mm
            : CustomerBillPrintLayout.A4Sheet;

        var header = new CustomerBillHeader
        {
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            CompanyAddress = company?.Address,
            CompanyPhone = company?.Phone,
            CustomerAccount = filter.Account,
            CustomerTitle = customer?.Title ?? filter.Account,
            CustomerPhone = customer?.Phone,
            CustomerAddress = customer?.Address,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            DateBasis = filter.DateBasis == "VoucherDate" ? "Voucher Date" : "Clearing Date",
            GeneratedAt = DateTime.Now,
            PreviousBalance = billResponse.Summary.PreviousBalance,
            TotalSales = billResponse.Summary.TotalSales,
            TotalPurchases = 0m,
            TotalSaleReturns = 0m,
            TotalPurchaseReturns = 0m,
            TotalBilling = billResponse.Summary.TotalSales,
            Payment = billResponse.Summary.Payment,
            ClosingBalance = billResponse.Summary.Balance,
            Layout = layout,
            IsWandaLayout = false,
            EnableCarriage = enableCarriage,
            ThankyouLine = thankYou,
            BaseUrl = filter.BaseUrl,
            QrPayment = new QrPaymentInfo
            {
                IsEnabled = qrEnabled,
                AccountTitle = qrTitle,
                AccountNumber = qrAcc,
                BankName = qrBank
            }
        };

        var document = new CustomerBillDocument(header, billResponse.Lines);
        return document.GeneratePdf();
    }

    public async Task<byte[]> GetCustomerBillBatchPdfAsync(CustomerBillBatchFilter filter, CancellationToken cancellationToken)
    {
        if (filter.Accounts == null || filter.Accounts.Count == 0)
            throw new BadRequestException("At least one customer account is required for batch generation.");

        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var accountIds = filter.Accounts
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var customerMap = await (from c in _chartOfAccountRepository.GetAll().AsNoTracking()
                                 join cd in _customerDetailRepository.GetAll().AsNoTracking() on c.Id equals cd.Id into cdj
                                 from cd in cdj.DefaultIfEmpty()
                                 where accountIds.Contains(c.Id)
                                 select new
                                 {
                                     c.Id,
                                     Title = c.Title,
                                     Phone = cd != null ? (cd.Phone1 ?? cd.SmsNumber) : null,
                                     Address = cd != null ? cd.Address : null
                                 }).ToDictionaryAsync(x => x.Id, x => x, cancellationToken);

        var settings = await _settingRepository.GetAll()
            .AsNoTracking()
            .Where(s => s.Key.StartsWith("Bill."))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        bool qrEnabled = filter.QrEnabled ?? (settings.TryGetValue("Bill.QrPayment.Enabled", out var qe) && string.Equals(qe, "true", StringComparison.OrdinalIgnoreCase));
        string qrTitle = settings.TryGetValue("Bill.QrPayment.AccountTitle", out var qt) ? (qt ?? string.Empty) : string.Empty;
        string qrAcc = settings.TryGetValue("Bill.QrPayment.AccountNumber", out var qa) ? (qa ?? string.Empty) : string.Empty;
        string qrBank = settings.TryGetValue("Bill.QrPayment.BankName", out var qb) ? (qb ?? string.Empty) : string.Empty;
        string thankYou = settings.TryGetValue("Bill.ThankYouMessage", out var ty) ? (ty ?? "Thank you for shopping with us!") : "Thank you for shopping with us!";

        string defaultFormat = settings.TryGetValue("Bill.DefaultFormat", out var df) ? (df ?? "A4") : "A4";
        string targetLayout = !string.IsNullOrWhiteSpace(filter.Layout) ? filter.Layout : defaultFormat;
        var layout = targetLayout.IndexOf("Thermal", StringComparison.OrdinalIgnoreCase) >= 0
            ? CustomerBillPrintLayout.Thermal80mm
            : CustomerBillPrintLayout.A4Sheet;

        var batchList = new List<(CustomerBillHeader Header, List<CustomerBillLineResponse> Lines)>();

        foreach (var accountId in accountIds)
        {
            try
            {
                var billFilter = new CustomerBillFilter
                {
                    Account = accountId,
                    FromDate = filter.FromDate,
                    ToDate = filter.ToDate,
                    DateBasis = filter.DateBasis,
                    Layout = filter.Layout,
                    QrEnabled = qrEnabled,
                    IsWandaLayout = false
                };

                var billResponse = await GetCustomerBillAsync(billFilter, cancellationToken);

                if (filter.OnlyWithActivity)
                {
                    bool hasTransactions = billResponse.Lines.Count > 0;
                    bool hasBalance = Math.Abs(billResponse.Summary.Balance) > 0.01m || Math.Abs(billResponse.Summary.PreviousBalance) > 0.01m;
                    if (!hasTransactions && !hasBalance)
                    {
                        continue;
                    }
                }

                customerMap.TryGetValue(accountId, out var custInfo);

                var header = new CustomerBillHeader
                {
                    CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
                    CompanyAddress = company?.Address,
                    CompanyPhone = company?.Phone,
                    CustomerAccount = accountId,
                    CustomerTitle = custInfo?.Title ?? accountId,
                    CustomerPhone = custInfo?.Phone,
                    CustomerAddress = custInfo?.Address,
                    FromDate = filter.FromDate,
                    ToDate = filter.ToDate,
                    DateBasis = filter.DateBasis == "VoucherDate" ? "Voucher Date" : "Clearing Date",
                    GeneratedAt = DateTime.Now,
                    PreviousBalance = billResponse.Summary.PreviousBalance,
                    TotalSales = billResponse.Summary.TotalSales,
                    TotalPurchases = 0m,
                    TotalSaleReturns = 0m,
                    TotalPurchaseReturns = 0m,
                    TotalBilling = billResponse.Summary.TotalSales,
                    Payment = billResponse.Summary.Payment,
                    ClosingBalance = billResponse.Summary.Balance,
                    Layout = layout,
                    IsWandaLayout = false,
                    ThankyouLine = thankYou,
                    BaseUrl = filter.BaseUrl,
                    QrPayment = new QrPaymentInfo
                    {
                        IsEnabled = qrEnabled,
                        AccountTitle = qrTitle,
                        AccountNumber = qrAcc,
                        BankName = qrBank
                    }
                };

                batchList.Add((header, billResponse.Lines));
            }
            catch
            {
                // Skip customer on query failure
            }
        }

        var batchDoc = new CustomerBillBatchDocument(batchList);
        return batchDoc.GeneratePdf();
    }

    public async Task<WandaCustomerBillResponse> GetWandaCustomerBillAsync(CustomerBillFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.Account))
            throw new BadRequestException("Account is required.");

        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var unitMap = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => !string.IsNullOrWhiteSpace(x.UnitId))
            .Select(x => new { Code = x.UnitId!, Title = x.Unit != null ? x.Unit.Title : x.UnitId! })
            .Distinct()
            .ToDictionaryAsync(x => x.Code, x => x.Title, cancellationToken);

        var customerDetail = await _customerDetailRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.Id == filter.Account)
            .Select(x => new { x.Id, x.ParentCustomerAccountId })
            .FirstOrDefaultAsync(cancellationToken);

        string? linkedMainAccountId = customerDetail?.ParentCustomerAccountId;
        string? linkedMainAccountTitle = null;
        decimal? linkedMainAccountBalance = null;

        var childAccounts = await _customerDetailRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.ParentCustomerAccountId == filter.Account)
            .Join(_chartOfAccountRepository.GetAll().AsNoTracking(),
                cd => cd.Id,
                ca => ca.Id,
                (cd, ca) => new { Id = cd.Id, Title = ca.Title })
            .ToListAsync(cancellationToken);

        var childAccountMap = childAccounts.ToDictionary(x => x.Id, x => x.Title);
        var targetSupplyAccounts = new HashSet<string>(childAccounts.Select(x => x.Id)) { filter.Account };

        var saleLinesRaw = await (
            from sd in _saleRepository.GetAll().AsNoTracking()
            join sm in _saleMasterRepository.GetAll().AsNoTracking()
                on new { sd.VType, sd.VNo } equals new { sm.VType, VNo = sm.VNo }
            where sm.AccountId == filter.Account
                  && sm.VDate >= filter.FromDate && sm.VDate <= filter.ToDate
            select new
            {
                Date = sm.VDate,
                VNo = sd.VType + "-" + sd.VNo,
                Seq = sd.Seq,
                Item = sd.Item != null ? sd.Item.Title : (sd.ItemId ?? string.Empty),
                UnitId = sd.UnitId ?? string.Empty,
                UnitTitle = sd.Unit != null ? sd.Unit.Title : (!string.IsNullOrWhiteSpace(sd.UnitId) && unitMap.ContainsKey(sd.UnitId) ? unitMap[sd.UnitId] : (sd.Item != null && sd.Item.DefaultUnit != null ? sd.Item.DefaultUnit.Title : (sd.Item != null && sd.Item.PrimaryUnit != null ? sd.Item.PrimaryUnit.Title : (sd.UnitId ?? string.Empty)))),
                Qty = sd.Qty,
                Rate = sd.GrossRate,
                AddLess = 0m,
                Carriage = sd.Carriage,
                Amount = sd.Amount,
                SecQty = sd.SecQty,
                SecRate = sd.SecRate,
                QtyInPack = sd.QtyInPack,
                SecUnitTitle = sd.SecUnit != null ? sd.SecUnit.Title : (!string.IsNullOrWhiteSpace(sd.SecUnitId) && unitMap.ContainsKey(sd.SecUnitId) ? unitMap[sd.SecUnitId] : (sd.Item != null && sd.Item.SecondaryUnit != null ? sd.Item.SecondaryUnit.Title : (sd.SecUnitId ?? string.Empty))),
                ReceiptAmount = sm.CashReceipt - (sm.CashBack ?? 0m),
                Imei = sd.Imei,
                Imei2 = sd.Imei2,
                PtaStatus = sd.PtaStatus,
                WarrantyMonths = sd.WarrantyMonths,
                ConditionNote = sd.ConditionNote
            }).ToListAsync(cancellationToken);

        var saleLines = new List<WandaCustomerBillLineResponse>();
        foreach (var group in saleLinesRaw.GroupBy(x => x.VNo))
        {
            bool first = true;
            foreach (var item in group.OrderBy(x => x.Seq))
            {
                saleLines.Add(new WandaCustomerBillLineResponse
                {
                    Date = item.Date,
                    VNo = item.VNo,
                    Item = item.Item,
                    UnitId = item.UnitId,
                    UnitTitle = item.UnitTitle,
                    Qty = item.Qty,
                    Rate = item.Rate,
                    AddLess = item.AddLess,
                    Carriage = item.Carriage,
                    Amount = item.Amount,
                    SecQty = item.SecQty,
                    SecRate = item.SecRate,
                    QtyInPack = item.QtyInPack,
                    SecUnitTitle = item.SecUnitTitle,
                    ReceiptDate = first && item.ReceiptAmount > 0 ? item.Date : null,
                    ReceiptAmount = first && item.ReceiptAmount > 0 ? item.ReceiptAmount : null,
                    Imei = item.Imei,
                    Imei2 = item.Imei2,
                    PtaStatus = item.PtaStatus,
                    WarrantyMonths = item.WarrantyMonths,
                    ConditionNote = item.ConditionNote,
                    TransactionType = "Sale"
                });
                first = false;
            }
        }

        var supplyLinesRaw = await (
            from ssd in _saleSupplyDetailRepository.GetAll().AsNoTracking()
            join ssm in _saleSupplyMasterRepository.GetAll().AsNoTracking()
                on new { ssd.VType, ssd.VNo } equals new { ssm.VType, VNo = ssm.VNo }
            where targetSupplyAccounts.Contains(ssd.CustomerAccountId)
                  && ssm.VDate >= filter.FromDate && ssm.VDate <= filter.ToDate
            orderby ssm.VDate, ssd.VType, ssd.VNo, ssd.Seq
            select new
            {
                ssm.VDate,
                ssd.VType,
                ssd.VNo,
                CustomerAccountId = ssd.CustomerAccountId,
                Item = ssm.Item != null ? ssm.Item.Title : (ssm.ItemId ?? string.Empty),
                UnitId = ssd.UnitId ?? string.Empty,
                UnitTitle = ssd.Unit != null ? ssd.Unit.Title : (!string.IsNullOrWhiteSpace(ssd.UnitId) && unitMap.ContainsKey(ssd.UnitId) ? unitMap[ssd.UnitId] : (ssm.Item != null && ssm.Item.DefaultUnit != null ? ssm.Item.DefaultUnit.Title : (ssm.Item != null && ssm.Item.PrimaryUnit != null ? ssm.Item.PrimaryUnit.Title : (ssd.UnitId ?? string.Empty)))),
                Qty = ssd.Qty,
                Rate = ssd.GrossRate,
                AddLess = ssd.AddLess,
                Carriage = ssd.Carriage,
                Amount = ssd.Amount,
                SecQty = ssd.SecQty,
                SecRate = ssd.SecRate,
                QtyInPack = ssd.QtyInPack,
                SecUnitTitle = ssd.SecUnit != null ? ssd.SecUnit.Title : (!string.IsNullOrWhiteSpace(ssd.SecUnitId) && unitMap.ContainsKey(ssd.SecUnitId) ? unitMap[ssd.SecUnitId] : (ssm.Item != null && ssm.Item.SecondaryUnit != null ? ssm.Item.SecondaryUnit.Title : (ssd.SecUnitId ?? string.Empty)))
            }).ToListAsync(cancellationToken);

        var supplyLines = supplyLinesRaw.Select(x => new WandaCustomerBillLineResponse
        {
            Date = x.VDate,
            VNo = x.VType + "-" + x.VNo,
            Item = x.Item,
            UnitId = x.UnitId,
            UnitTitle = x.UnitTitle,
            Qty = x.Qty,
            Rate = x.Rate,
            AddLess = x.AddLess,
            Carriage = x.Carriage,
            Amount = x.Amount,
            SecQty = x.SecQty,
            SecRate = x.SecRate,
            QtyInPack = x.QtyInPack,
            SecUnitTitle = x.SecUnitTitle,
            ReceiptDate = null,
            ReceiptAmount = null,
            TransactionType = "Sale",
            SubAccountId = x.CustomerAccountId != filter.Account ? x.CustomerAccountId : null,
            SubAccountTitle = x.CustomerAccountId != filter.Account && childAccountMap.TryGetValue(x.CustomerAccountId, out var st) ? st : null
        }).ToList();

        bool useClearingDate = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(linkedMainAccountId))
        {
            var mainAcc = await _chartOfAccountRepository.GetByIdAsync(linkedMainAccountId, cancellationToken);
            linkedMainAccountTitle = mainAcc?.Title;

            linkedMainAccountBalance = await _glRepository.GetAll()
                .AsNoTracking()
                .Where(x => (x.DrAccountId == linkedMainAccountId || x.CrAccountId == linkedMainAccountId)
                            && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate))
                .Select(x => (x.DrAccountId == linkedMainAccountId ? x.Amount : 0m) - (x.CrAccountId == linkedMainAccountId ? x.Amount : 0m))
                .SumAsync(cancellationToken);
        }

        var saleReturnLines = await (
            from srd in _saleRetDetailRepository.GetAll().AsNoTracking()
            join srm in _saleRetMasterRepository.GetAll().AsNoTracking()
                on new { srd.VType, srd.VNo } equals new { srm.VType, VNo = srm.VNo }
            where srm.AccountId == filter.Account
                  && srm.VDate >= filter.FromDate && srm.VDate <= filter.ToDate
            orderby srm.VDate, srd.VType, srd.VNo, srd.Seq
            select new WandaCustomerBillLineResponse
            {
                Date = srm.VDate,
                VNo = srd.VType + "-" + srd.VNo,
                Item = "[Sale Return] " + (srd.Item != null ? srd.Item.Title : (srd.ItemId ?? string.Empty)),
                UnitId = srd.UnitId ?? string.Empty,
                UnitTitle = srd.Unit != null ? srd.Unit.Title : (!string.IsNullOrWhiteSpace(srd.UnitId) && unitMap.ContainsKey(srd.UnitId) ? unitMap[srd.UnitId] : (srd.Item != null && srd.Item.DefaultUnit != null ? srd.Item.DefaultUnit.Title : (srd.Item != null && srd.Item.PrimaryUnit != null ? srd.Item.PrimaryUnit.Title : (srd.UnitId ?? string.Empty)))),
                Qty = srd.Qty,
                Rate = srd.GrossRate ?? 0m,
                AddLess = 0m,
                Carriage = 0m,
                Amount = -(srd.Amount ?? 0m),
                SecQty = srd.SecQty,
                SecRate = srd.SecRate,
                QtyInPack = srd.QtyInPack,
                SecUnitTitle = srd.SecUnit != null ? srd.SecUnit.Title : (!string.IsNullOrWhiteSpace(srd.SecUnitId) && unitMap.ContainsKey(srd.SecUnitId) ? unitMap[srd.SecUnitId] : (srd.Item != null && srd.Item.SecondaryUnit != null ? srd.Item.SecondaryUnit.Title : (srd.SecUnitId ?? string.Empty))),
                ReceiptDate = null,
                ReceiptAmount = null,
                Imei = srd.Imei,
                Imei2 = srd.Imei2,
                TransactionType = "SaleReturn"
            }).ToListAsync(cancellationToken);

        var purchaseLines = await (
            from pd in _purchaseDetailRepository.GetAll().AsNoTracking()
            join pm in _purchaseMasterRepository.GetAll().AsNoTracking()
                on new { pd.VType, pd.VNo } equals new { pm.VType, VNo = pm.VNo }
            where pm.AccountId == filter.Account
                  && pm.VDate >= filter.FromDate && pm.VDate <= filter.ToDate
            orderby pm.VDate, pd.VType, pd.VNo, pd.Seq
            select new WandaCustomerBillLineResponse
            {
                Date = pm.VDate,
                VNo = pd.VType + "-" + pd.VNo,
                Item = "[Purchase] " + (pd.Item != null ? pd.Item.Title : (pd.ItemId ?? string.Empty)),
                UnitId = pd.UnitId ?? string.Empty,
                UnitTitle = pd.Unit != null ? pd.Unit.Title : (!string.IsNullOrWhiteSpace(pd.UnitId) && unitMap.ContainsKey(pd.UnitId) ? unitMap[pd.UnitId] : (pd.Item != null && pd.Item.DefaultUnit != null ? pd.Item.DefaultUnit.Title : (pd.Item != null && pd.Item.PrimaryUnit != null ? pd.Item.PrimaryUnit.Title : (pd.UnitId ?? string.Empty)))),
                Qty = pd.Qty,
                Rate = pd.Rate,
                AddLess = pd.AddLess,
                Carriage = 0m,
                Amount = -(pd.Amount ?? 0m),
                SecQty = pd.SecQty,
                SecRate = pd.SecRate,
                QtyInPack = pd.QtyInPack,
                SecUnitTitle = pd.SecUnit != null ? pd.SecUnit.Title : (!string.IsNullOrWhiteSpace(pd.SecUnitId) && unitMap.ContainsKey(pd.SecUnitId) ? unitMap[pd.SecUnitId] : (pd.Item != null && pd.Item.SecondaryUnit != null ? pd.Item.SecondaryUnit.Title : (pd.SecUnitId ?? string.Empty))),
                ReceiptDate = null,
                ReceiptAmount = null,
                Imei = pd.Imei,
                Imei2 = pd.Imei2,
                PtaStatus = pd.PtaStatus,
                ConditionNote = pd.ConditionNote,
                TransactionType = "Purchase"
            }).ToListAsync(cancellationToken);

        var purchaseRetLines = await (
            from prd in _purchaseRetDetailRepository.GetAll().AsNoTracking()
            join prm in _purchaseRetMasterRepository.GetAll().AsNoTracking()
                on new { prd.VType, prd.VNo } equals new { prm.VType, VNo = prm.VNo }
            where prm.AccountId == filter.Account
                  && prm.VDate >= filter.FromDate && prm.VDate <= filter.ToDate
            orderby prm.VDate, prd.VType, prd.VNo, prd.Seq
            select new WandaCustomerBillLineResponse
            {
                Date = prm.VDate,
                VNo = prd.VType + "-" + prd.VNo,
                Item = "[Purchase Return] " + (prd.Item != null ? prd.Item.Title : (prd.ItemId ?? string.Empty)),
                UnitId = prd.UnitId ?? string.Empty,
                UnitTitle = prd.Unit != null ? prd.Unit.Title : (!string.IsNullOrWhiteSpace(prd.UnitId) && unitMap.ContainsKey(prd.UnitId) ? unitMap[prd.UnitId] : (prd.Item != null && prd.Item.DefaultUnit != null ? prd.Item.DefaultUnit.Title : (prd.Item != null && prd.Item.PrimaryUnit != null ? prd.Item.PrimaryUnit.Title : (prd.UnitId ?? string.Empty)))),
                Qty = prd.Qty,
                Rate = prd.Rate,
                AddLess = 0m,
                Carriage = 0m,
                Amount = prd.Amount ?? 0m,
                SecQty = prd.SecQty,
                SecRate = prd.SecRate,
                QtyInPack = prd.QtyInPack,
                SecUnitTitle = prd.SecUnit != null ? prd.SecUnit.Title : (!string.IsNullOrWhiteSpace(prd.SecUnitId) && unitMap.ContainsKey(prd.SecUnitId) ? unitMap[prd.SecUnitId] : (prd.Item != null && prd.Item.SecondaryUnit != null ? prd.Item.SecondaryUnit.Title : (prd.SecUnitId ?? string.Empty))),
                ReceiptDate = null,
                ReceiptAmount = null,
                Imei = prd.Imei,
                Imei2 = prd.Imei2,
                TransactionType = "PurchaseReturn"
            }).ToListAsync(cancellationToken);

        var standaloneReceipts = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.CrAccountId == filter.Account
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                        && (x.VType == "RV" || x.VType == "JV"))
            .OrderBy(x => x.VDate)
            .ThenBy(x => x.VType)
            .ThenBy(x => x.VoucherNo)
            .ThenBy(x => x.VSeq)
            .Select(x => new WandaCustomerBillLineResponse
            {
                Date = useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate,
                VNo = x.VType + "-" + x.VoucherNo,
                Item = !string.IsNullOrWhiteSpace(x.Remarks) ? x.Remarks : (x.Narration != null ? x.Narration.Title : "Payment Received"),
                UnitId = string.Empty,
                UnitTitle = string.Empty,
                Qty = 0,
                Rate = 0,
                AddLess = 0,
                Carriage = 0,
                Amount = 0,
                ReceiptDate = useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate,
                ReceiptAmount = x.Amount,
                TransactionType = "Receipt"
            })
            .ToListAsync(cancellationToken);

        var combinedLines = saleLines
            .Concat(supplyLines)
            .Concat(saleReturnLines)
            .Concat(purchaseLines)
            .Concat(purchaseRetLines)
            .Concat(standaloneReceipts);

        var lines = combinedLines
            .OrderBy(x => x.Date)
            .ThenBy(x => x.VNo)
            .ToList();

        var previousBalance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                        && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) < filter.FromDate))
            .Select(x => (x.DrAccountId == filter.Account ? x.Amount : 0m) - (x.CrAccountId == filter.Account ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        var receipts = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.CrAccountId == filter.Account
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                        && (x.VType == "SL" || x.VType == "SP" || x.VType == "RV" || x.VType == "JV"))
            .SumAsync(x => x.Amount, cancellationToken);

        var refunds = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.DrAccountId == filter.Account
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                        && x.VType == "PV")
            .SumAsync(x => x.Amount, cancellationToken);

        var payment = receipts - refunds;

        var balance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                        && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate))
            .Select(x => (x.DrAccountId == filter.Account ? x.Amount : 0m) - (x.CrAccountId == filter.Account ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        decimal totalSales = saleLines.Sum(x => x.Amount) + supplyLines.Sum(x => x.Amount);
        decimal totalPurchases = purchaseLines.Sum(x => Math.Abs(x.Amount));
        decimal totalSaleReturns = saleReturnLines.Sum(x => Math.Abs(x.Amount));
        decimal totalPurchaseReturns = purchaseRetLines.Sum(x => x.Amount);
        decimal totalBill = totalSales - totalPurchases - totalSaleReturns + totalPurchaseReturns;

        return new WandaCustomerBillResponse
        {
            Lines = lines,
            LinkedMainAccountId = linkedMainAccountId,
            LinkedMainAccountTitle = linkedMainAccountTitle,
            LinkedMainAccountBalance = linkedMainAccountBalance,
            Summary = new WandaCustomerBillSummaryResponse
            {
                PreviousBalance = previousBalance,
                TotalSales = totalSales,
                TotalPurchases = totalPurchases,
                TotalSaleReturns = totalSaleReturns,
                TotalPurchaseReturns = totalPurchaseReturns,
                TotalBill = totalBill,
                Payment = payment,
                Balance = balance
            }
        };
    }

    public async Task<byte[]> GetWandaCustomerBillPdfAsync(CustomerBillFilter filter, CancellationToken cancellationToken)
    {
        var billResponse = await GetWandaCustomerBillAsync(filter, cancellationToken);

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var customer = await (from c in _chartOfAccountRepository.GetAll().AsNoTracking()
                              join cd in _customerDetailRepository.GetAll().AsNoTracking() on c.Id equals cd.Id into cdj
                              from cd in cdj.DefaultIfEmpty()
                              where c.Id == filter.Account
                              select new
                              {
                                  Title = c.Title,
                                  Phone = cd != null ? (cd.Phone1 ?? cd.SmsNumber) : null,
                                  Address = cd != null ? cd.Address : null
                              }).FirstOrDefaultAsync(cancellationToken);

        var settings = await _settingRepository.GetAll()
            .AsNoTracking()
            .Where(s => s.Key.StartsWith("Bill."))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        bool qrEnabled = filter.QrEnabled ?? (settings.TryGetValue("Bill.QrPayment.Enabled", out var qe) && string.Equals(qe, "true", StringComparison.OrdinalIgnoreCase));
        string qrTitle = settings.TryGetValue("Bill.QrPayment.AccountTitle", out var qt) ? (qt ?? string.Empty) : string.Empty;
        string qrAcc = settings.TryGetValue("Bill.QrPayment.AccountNumber", out var qa) ? (qa ?? string.Empty) : string.Empty;
        string qrBank = settings.TryGetValue("Bill.QrPayment.BankName", out var qb) ? (qb ?? string.Empty) : string.Empty;
        string thankYou = settings.TryGetValue("Bill.ThankYouMessage", out var ty) ? (ty ?? "Thank you for shopping with us!") : "Thank you for shopping with us!";

        var carriageSetting = await _settingRepository.GetAll()
            .AsNoTracking()
            .Where(s => s.Key == "Transaction.EnableCarriage")
            .Select(s => s.Value)
            .FirstOrDefaultAsync(cancellationToken);
        bool enableCarriage = string.Equals(carriageSetting, "true", StringComparison.OrdinalIgnoreCase);

        string defaultFormat = settings.TryGetValue("Bill.DefaultFormat", out var df) ? (df ?? "A4") : "A4";
        string targetLayout = !string.IsNullOrWhiteSpace(filter.Layout) ? filter.Layout : defaultFormat;
        var layout = targetLayout.IndexOf("Thermal", StringComparison.OrdinalIgnoreCase) >= 0
            ? CustomerBillPrintLayout.Thermal80mm
            : CustomerBillPrintLayout.A4Sheet;

        var header = new CustomerBillHeader
        {
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            CompanyAddress = company?.Address,
            CompanyPhone = company?.Phone,
            CustomerAccount = filter.Account,
            CustomerTitle = customer?.Title ?? filter.Account,
            CustomerPhone = customer?.Phone,
            CustomerAddress = customer?.Address,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            DateBasis = filter.DateBasis == "VoucherDate" ? "Voucher Date" : "Clearing Date",
            GeneratedAt = DateTime.Now,
            PreviousBalance = billResponse.Summary.PreviousBalance,
            TotalSales = billResponse.Summary.TotalSales,
            TotalPurchases = billResponse.Summary.TotalPurchases,
            TotalSaleReturns = billResponse.Summary.TotalSaleReturns,
            TotalPurchaseReturns = billResponse.Summary.TotalPurchaseReturns,
            TotalBilling = billResponse.Summary.TotalBill,
            Payment = billResponse.Summary.Payment,
            ClosingBalance = billResponse.Summary.Balance,
            Layout = layout,
            IsWandaLayout = true,
            EnableCarriage = enableCarriage,
            WithoutBalance = filter.WithoutBalance,
            ThankyouLine = thankYou,
            BaseUrl = filter.BaseUrl,
            QrPayment = new QrPaymentInfo
            {
                IsEnabled = qrEnabled,
                AccountTitle = qrTitle,
                AccountNumber = qrAcc,
                BankName = qrBank
            }
        };

        var document = new WandaCustomerBillDocument(header, billResponse.Lines);
        return document.GeneratePdf();
    }

    public async Task<byte[]> GetWandaCustomerBillBatchPdfAsync(CustomerBillBatchFilter filter, CancellationToken cancellationToken)
    {
        if (filter.Accounts == null || filter.Accounts.Count == 0)
            throw new BadRequestException("At least one customer account is required for batch generation.");

        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var accountIds = filter.Accounts
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var customerMap = await (from c in _chartOfAccountRepository.GetAll().AsNoTracking()
                                 join cd in _customerDetailRepository.GetAll().AsNoTracking() on c.Id equals cd.Id into cdj
                                 from cd in cdj.DefaultIfEmpty()
                                 where accountIds.Contains(c.Id)
                                 select new
                                 {
                                     c.Id,
                                     Title = c.Title,
                                     Phone = cd != null ? (cd.Phone1 ?? cd.SmsNumber) : null,
                                     Address = cd != null ? cd.Address : null
                                 }).ToDictionaryAsync(x => x.Id, x => x, cancellationToken);

        var settings = await _settingRepository.GetAll()
            .AsNoTracking()
            .Where(s => s.Key.StartsWith("Bill."))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        bool qrEnabled = filter.QrEnabled ?? (settings.TryGetValue("Bill.QrPayment.Enabled", out var qe) && string.Equals(qe, "true", StringComparison.OrdinalIgnoreCase));
        string qrTitle = settings.TryGetValue("Bill.QrPayment.AccountTitle", out var qt) ? (qt ?? string.Empty) : string.Empty;
        string qrAcc = settings.TryGetValue("Bill.QrPayment.AccountNumber", out var qa) ? (qa ?? string.Empty) : string.Empty;
        string qrBank = settings.TryGetValue("Bill.QrPayment.BankName", out var qb) ? (qb ?? string.Empty) : string.Empty;
        string thankYou = settings.TryGetValue("Bill.ThankYouMessage", out var ty) ? (ty ?? "Thank you for shopping with us!") : "Thank you for shopping with us!";

        string defaultFormat = settings.TryGetValue("Bill.DefaultFormat", out var df) ? (df ?? "A4") : "A4";
        string targetLayout = !string.IsNullOrWhiteSpace(filter.Layout) ? filter.Layout : defaultFormat;
        var layout = targetLayout.IndexOf("Thermal", StringComparison.OrdinalIgnoreCase) >= 0
            ? CustomerBillPrintLayout.Thermal80mm
            : CustomerBillPrintLayout.A4Sheet;

        var batchList = new List<(CustomerBillHeader Header, List<WandaCustomerBillLineResponse> Lines)>();

        foreach (var accountId in accountIds)
        {
            try
            {
                var billFilter = new CustomerBillFilter
                {
                    Account = accountId,
                    FromDate = filter.FromDate,
                    ToDate = filter.ToDate,
                    DateBasis = filter.DateBasis,
                    Layout = filter.Layout,
                    QrEnabled = qrEnabled,
                    IsWandaLayout = true,
                    WithoutBalance = filter.WithoutBalance
                };

                var billResponse = await GetWandaCustomerBillAsync(billFilter, cancellationToken);

                if (filter.OnlyWithActivity)
                {
                    bool hasTransactions = billResponse.Lines.Count > 0;
                    bool hasBalance = !filter.WithoutBalance && (Math.Abs(billResponse.Summary.Balance) > 0.01m || Math.Abs(billResponse.Summary.PreviousBalance) > 0.01m);
                    if (!hasTransactions && !hasBalance)
                    {
                        continue;
                    }
                }

                customerMap.TryGetValue(accountId, out var custInfo);

                var header = new CustomerBillHeader
                {
                    CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
                    CompanyAddress = company?.Address,
                    CompanyPhone = company?.Phone,
                    CustomerAccount = accountId,
                    CustomerTitle = custInfo?.Title ?? accountId,
                    CustomerPhone = custInfo?.Phone,
                    CustomerAddress = custInfo?.Address,
                    FromDate = filter.FromDate,
                    ToDate = filter.ToDate,
                    DateBasis = filter.DateBasis == "VoucherDate" ? "Voucher Date" : "Clearing Date",
                    GeneratedAt = DateTime.Now,
                    PreviousBalance = billResponse.Summary.PreviousBalance,
                    TotalSales = billResponse.Summary.TotalSales,
                    TotalPurchases = billResponse.Summary.TotalPurchases,
                    TotalSaleReturns = billResponse.Summary.TotalSaleReturns,
                    TotalPurchaseReturns = billResponse.Summary.TotalPurchaseReturns,
                    TotalBilling = billResponse.Summary.TotalBill,
                    Payment = billResponse.Summary.Payment,
                    ClosingBalance = billResponse.Summary.Balance,
                    Layout = layout,
                    IsWandaLayout = true,
                    WithoutBalance = filter.WithoutBalance,
                    ThankyouLine = thankYou,
                    BaseUrl = filter.BaseUrl,
                    QrPayment = new QrPaymentInfo
                    {
                        IsEnabled = qrEnabled,
                        AccountTitle = qrTitle,
                        AccountNumber = qrAcc,
                        BankName = qrBank
                    }
                };

                batchList.Add((header, billResponse.Lines));
            }
            catch
            {
                // Skip customer on query failure
            }
        }

        var batchDoc = new WandaCustomerBillBatchDocument(batchList);
        return batchDoc.GeneratePdf();
    }

    public async Task<VendorBillResponse> GetVendorBillAsync(VendorBillFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.Account))
            throw new BadRequestException("Account is required.");

        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var unitMap = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => !string.IsNullOrWhiteSpace(x.UnitId))
            .Select(x => new { Code = x.UnitId!, Title = x.Unit != null ? (x.Unit.ShortTitle ?? x.Unit.Title) : x.UnitId! })
            .Distinct()
            .ToDictionaryAsync(x => x.Code, x => x.Title, cancellationToken);

        var rawPurchaseLines = await (
            from pd in _purchaseDetailRepository.GetAll().AsNoTracking()
            join pm in _purchaseMasterRepository.GetAll().AsNoTracking()
                on new { pd.VType, pd.VNo } equals new { pm.VType, VNo = pm.VNo }
            where pm.AccountId == filter.Account
                  && pm.VDate >= filter.FromDate && pm.VDate <= filter.ToDate
            orderby pm.VDate, pd.VType, pd.VNo, pd.Seq
            select new
            {
                Date = pm.VDate,
                VNo = pd.VType + "-" + pd.VNo,
                Item = pd.Item != null ? pd.Item.Title : (pd.ItemId ?? string.Empty),
                UnitId = pd.UnitId ?? string.Empty,
                PrimaryUnitId = pd.Item != null ? (pd.Item.PrimaryUnitId ?? pd.UnitId) : pd.UnitId,
                AdditionalUnits = pd.Item != null ? pd.Item.AdditionalUnits : null,
                UnitTitle = pd.Unit != null ? (pd.Unit.ShortTitle ?? pd.Unit.Title) : (!string.IsNullOrWhiteSpace(pd.UnitId) && unitMap.ContainsKey(pd.UnitId) ? unitMap[pd.UnitId] : (pd.Item != null && pd.Item.DefaultUnit != null ? (pd.Item.DefaultUnit.ShortTitle ?? pd.Item.DefaultUnit.Title) : (pd.Item != null && pd.Item.PrimaryUnit != null ? (pd.Item.PrimaryUnit.ShortTitle ?? pd.Item.PrimaryUnit.Title) : (pd.UnitId ?? string.Empty)))),
                Qty = pd.Qty,
                Rate = pd.Rate,
                AddLess = pd.AddLess,
                Carriage = 0m,
                Amount = pd.Amount ?? 0m,
                Imei = pd.Imei,
                Imei2 = pd.Imei2,
                PtaStatus = pd.PtaStatus,
                WarrantyMonths = (int?)null,
                ConditionNote = pd.ConditionNote
            }).ToListAsync(cancellationToken);

        var rawPurchaseRetLines = await (
            from prd in _purchaseRetDetailRepository.GetAll().AsNoTracking()
            join prm in _purchaseRetMasterRepository.GetAll().AsNoTracking()
                on new { prd.VType, prd.VNo } equals new { prm.VType, VNo = prm.VNo }
            where prm.AccountId == filter.Account
                  && prm.VDate >= filter.FromDate && prm.VDate <= filter.ToDate
            orderby prm.VDate, prd.VType, prd.VNo, prd.Seq
            select new
            {
                Date = prm.VDate,
                VNo = prd.VType + "-" + prd.VNo,
                Item = "[Purchase Return] " + (prd.Item != null ? prd.Item.Title : (prd.ItemId ?? string.Empty)),
                UnitId = prd.UnitId ?? string.Empty,
                PrimaryUnitId = prd.Item != null ? (prd.Item.PrimaryUnitId ?? prd.UnitId) : prd.UnitId,
                AdditionalUnits = prd.Item != null ? prd.Item.AdditionalUnits : null,
                UnitTitle = prd.Unit != null ? (prd.Unit.ShortTitle ?? prd.Unit.Title) : (!string.IsNullOrWhiteSpace(prd.UnitId) && unitMap.ContainsKey(prd.UnitId) ? unitMap[prd.UnitId] : (prd.Item != null && prd.Item.DefaultUnit != null ? (prd.Item.DefaultUnit.ShortTitle ?? prd.Item.DefaultUnit.Title) : (prd.Item != null && prd.Item.PrimaryUnit != null ? (prd.Item.PrimaryUnit.ShortTitle ?? prd.Item.PrimaryUnit.Title) : (prd.UnitId ?? string.Empty)))),
                Qty = prd.Qty,
                Rate = prd.Rate,
                AddLess = 0m,
                Carriage = 0m,
                Amount = -(prd.Amount ?? 0m),
                Imei = prd.Imei,
                Imei2 = prd.Imei2,
                PtaStatus = (string?)null,
                WarrantyMonths = (int?)null,
                ConditionNote = (string?)null
            }).ToListAsync(cancellationToken);

        var primaryUnitIds = rawPurchaseLines
            .Where(x => string.IsNullOrWhiteSpace(x.AdditionalUnits) && !string.IsNullOrWhiteSpace(x.PrimaryUnitId))
            .Select(x => x.PrimaryUnitId!)
            .Concat(rawPurchaseRetLines
                .Where(x => string.IsNullOrWhiteSpace(x.AdditionalUnits) && !string.IsNullOrWhiteSpace(x.PrimaryUnitId))
                .Select(x => x.PrimaryUnitId!))
            .Distinct()
            .ToList();

        var subUnits = primaryUnitIds.Count == 0
            ? new List<Unit>()
            : await _unitRepository.GetAll()
                .AsNoTracking()
                .Where(u => u.ParentUnitId != null && u.ConversionRatio > 1m && primaryUnitIds.Contains(u.ParentUnitId))
                .ToListAsync(cancellationToken);

        var purchaseLines = rawPurchaseLines.Select(x =>
        {
            var (displayQty, displayUnit, _) = ItemUnitDisplayHelper.FormatQty(
                x.Qty, x.PrimaryUnitId, x.UnitTitle, x.AdditionalUnits, subUnits);
            return new VendorBillLineResponse
            {
                Date = x.Date,
                VNo = x.VNo,
                Item = x.Item,
                UnitId = x.UnitId,
                UnitTitle = displayUnit,
                Qty = displayQty,
                Rate = x.Rate,
                AddLess = x.AddLess,
                Carriage = x.Carriage,
                Amount = x.Amount,
                Imei = x.Imei,
                Imei2 = x.Imei2,
                PtaStatus = x.PtaStatus,
                WarrantyMonths = x.WarrantyMonths,
                ConditionNote = x.ConditionNote
            };
        }).ToList();

        var purchaseRetLines = rawPurchaseRetLines.Select(x =>
        {
            var (displayQty, displayUnit, _) = ItemUnitDisplayHelper.FormatQty(
                x.Qty, x.PrimaryUnitId, x.UnitTitle, x.AdditionalUnits, subUnits);
            return new VendorBillLineResponse
            {
                Date = x.Date,
                VNo = x.VNo,
                Item = x.Item,
                UnitId = x.UnitId,
                UnitTitle = displayUnit,
                Qty = displayQty,
                Rate = x.Rate,
                AddLess = x.AddLess,
                Carriage = x.Carriage,
                Amount = x.Amount,
                Imei = x.Imei,
                Imei2 = x.Imei2,
                PtaStatus = x.PtaStatus,
                WarrantyMonths = x.WarrantyMonths,
                ConditionNote = x.ConditionNote
            };
        }).ToList();

        bool useClearingDate = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase);

        var lines = purchaseLines
            .Concat(purchaseRetLines)
            .OrderBy(x => x.Date)
            .ThenBy(x => x.VNo)
            .ToList();

        var previousBalance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                        && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) < filter.FromDate))
            .Select(x => (x.CrAccountId == filter.Account ? x.Amount : 0m) - (x.DrAccountId == filter.Account ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        var payments = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.DrAccountId == filter.Account
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                        && (x.VType == "PU" || x.VType == "PV" || x.VType == "JV" || x.VType == "CP" || x.VType == "BP"))
            .SumAsync(x => x.Amount, cancellationToken);

        var refunds = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.CrAccountId == filter.Account
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                        && x.VType == "RV")
            .SumAsync(x => x.Amount, cancellationToken);

        var netPayments = payments - refunds;

        var balance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                        && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate))
            .Select(x => (x.CrAccountId == filter.Account ? x.Amount : 0m) - (x.DrAccountId == filter.Account ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        decimal totalPurchases = lines.Sum(x => x.Amount);

        return new VendorBillResponse
        {
            Lines = lines,
            Summary = new VendorBillSummaryResponse
            {
                PreviousBalance = previousBalance,
                TotalPurchases = totalPurchases,
                Payment = netPayments,
                Balance = balance
            }
        };
    }

    public async Task<byte[]> GetVendorBillPdfAsync(VendorBillFilter filter, CancellationToken cancellationToken)
    {
        var billResponse = await GetVendorBillAsync(filter, cancellationToken);

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var vendor = await (from c in _chartOfAccountRepository.GetAll().AsNoTracking()
                            join sd in _supplierDetailRepository.GetAll().AsNoTracking() on c.Id equals sd.Id into sdj
                            from sd in sdj.DefaultIfEmpty()
                            where c.Id == filter.Account
                            select new
                            {
                                Title = c.Title,
                                Phone = sd != null ? (sd.Phone1 ?? sd.SmsNumber) : null,
                                Address = sd != null ? sd.Address : null
                            }).FirstOrDefaultAsync(cancellationToken);

        var layout = string.Equals(filter.Layout, "Thermal", StringComparison.OrdinalIgnoreCase)
            ? VendorBillPrintLayout.Thermal80mm
            : VendorBillPrintLayout.A4Sheet;

        var header = new VendorBillHeader
        {
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            CompanyAddress = company?.Address,
            CompanyPhone = company?.Phone,
            VendorAccount = filter.Account,
            VendorTitle = vendor?.Title ?? filter.Account,
            VendorPhone = vendor?.Phone,
            VendorAddress = vendor?.Address,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            DateBasis = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase) ? "Clearing Date" : "Voucher Date",
            GeneratedAt = DateTime.Now,
            PreviousBalance = billResponse.Summary.PreviousBalance,
            TotalPurchases = billResponse.Summary.TotalPurchases,
            TotalBilling = billResponse.Summary.TotalPurchases,
            Payment = billResponse.Summary.Payment,
            ClosingBalance = billResponse.Summary.Balance,
            Layout = layout,
            BaseUrl = filter.BaseUrl
        };

        var doc = new VendorBillDocument(header, billResponse.Lines);
        return doc.GeneratePdf();
    }

    public async Task<byte[]> GetVendorBillBatchPdfAsync(VendorBillBatchFilter filter, CancellationToken cancellationToken)
    {
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var accounts = filter.Accounts ?? new List<string>();
        if (accounts.Count == 0)
        {
            accounts = await _chartOfAccountRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.AccLevel == ChartOfAccountConstants.Levels.Detail && x.Id.StartsWith(ChartOfAccountConstants.Prefixes.VendorBillLegacy))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
        }

        var company = await _companyDetailRepository.GetAll().AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var vendorDetails = await (from c in _chartOfAccountRepository.GetAll().AsNoTracking()
                                   join sd in _supplierDetailRepository.GetAll().AsNoTracking() on c.Id equals sd.Id into sdj
                                   from sd in sdj.DefaultIfEmpty()
                                   where accounts.Contains(c.Id)
                                   select new
                                   {
                                       c.Id,
                                       c.Title,
                                       Phone = sd != null ? (sd.Phone1 ?? sd.SmsNumber) : null,
                                       Address = sd != null ? sd.Address : null
                                   }).ToListAsync(cancellationToken);

        var vendorMap = vendorDetails.ToDictionary(x => x.Id, x => x);

        var layout = string.Equals(filter.Layout, "Thermal", StringComparison.OrdinalIgnoreCase)
            ? VendorBillPrintLayout.Thermal80mm
            : VendorBillPrintLayout.A4Sheet;

        var batchList = new List<(VendorBillHeader Header, List<VendorBillLineResponse> Lines)>();

        foreach (var accountId in accounts)
        {
            try
            {
                var billFilter = new VendorBillFilter
                {
                    Account = accountId,
                    FromDate = filter.FromDate,
                    ToDate = filter.ToDate,
                    DateBasis = filter.DateBasis,
                    Layout = filter.Layout,
                    IsWandaLayout = false
                };

                var billResponse = await GetVendorBillAsync(billFilter, cancellationToken);
                vendorMap.TryGetValue(accountId, out var vInfo);

                var header = new VendorBillHeader
                {
                    CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
                    CompanyAddress = company?.Address,
                    CompanyPhone = company?.Phone,
                    VendorAccount = accountId,
                    VendorTitle = vInfo?.Title ?? accountId,
                    VendorPhone = vInfo?.Phone,
                    VendorAddress = vInfo?.Address,
                    FromDate = filter.FromDate,
                    ToDate = filter.ToDate,
                    DateBasis = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase) ? "Clearing Date" : "Voucher Date",
                    GeneratedAt = DateTime.Now,
                    PreviousBalance = billResponse.Summary.PreviousBalance,
                    TotalPurchases = billResponse.Summary.TotalPurchases,
                    TotalBilling = billResponse.Summary.TotalPurchases,
                    Payment = billResponse.Summary.Payment,
                    ClosingBalance = billResponse.Summary.Balance,
                    Layout = layout,
                    BaseUrl = filter.BaseUrl
                };

                batchList.Add((header, billResponse.Lines));
            }
            catch
            {
                // Skip vendor on failure
            }
        }

        var batchDoc = new VendorBillBatchDocument(batchList);
        return batchDoc.GeneratePdf();
    }

    public async Task<WandaVendorBillResponse> GetWandaVendorBillAsync(VendorBillFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.Account))
            throw new BadRequestException("Account is required.");

        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var unitMap = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => !string.IsNullOrWhiteSpace(x.UnitId))
            .Select(x => new { Code = x.UnitId!, Title = x.Unit != null ? x.Unit.Title : x.UnitId! })
            .Distinct()
            .ToDictionaryAsync(x => x.Code, x => x.Title, cancellationToken);

        var purchaseLinesRaw = await (
            from pd in _purchaseDetailRepository.GetAll().AsNoTracking()
            join pm in _purchaseMasterRepository.GetAll().AsNoTracking()
                on new { pd.VType, pd.VNo } equals new { pm.VType, VNo = pm.VNo }
            where pm.AccountId == filter.Account
                  && pm.VDate >= filter.FromDate && pm.VDate <= filter.ToDate
            select new
            {
                Date = pm.VDate,
                VNo = pd.VType + "-" + pd.VNo,
                Seq = pd.Seq,
                Item = pd.Item != null ? pd.Item.Title : (pd.ItemId ?? string.Empty),
                UnitId = pd.UnitId ?? string.Empty,
                UnitTitle = pd.Unit != null ? pd.Unit.Title : (!string.IsNullOrWhiteSpace(pd.UnitId) && unitMap.ContainsKey(pd.UnitId) ? unitMap[pd.UnitId] : (pd.Item != null && pd.Item.DefaultUnit != null ? pd.Item.DefaultUnit.Title : (pd.Item != null && pd.Item.PrimaryUnit != null ? pd.Item.PrimaryUnit.Title : (pd.UnitId ?? string.Empty)))),
                Qty = pd.Qty,
                Rate = pd.Rate,
                AddLess = pd.AddLess,
                Carriage = 0m,
                Amount = pd.Amount ?? 0m,
                SecQty = pd.SecQty,
                SecRate = pd.SecRate,
                QtyInPack = pd.QtyInPack,
                SecUnitTitle = pd.SecUnit != null ? pd.SecUnit.Title : (!string.IsNullOrWhiteSpace(pd.SecUnitId) && unitMap.ContainsKey(pd.SecUnitId) ? unitMap[pd.SecUnitId] : (pd.Item != null && pd.Item.SecondaryUnit != null ? pd.Item.SecondaryUnit.Title : (pd.SecUnitId ?? string.Empty))),
                PaymentAmount = pm.CashPaid - (pm.CashBack ?? 0m),
                Imei = pd.Imei,
                Imei2 = pd.Imei2,
                PtaStatus = pd.PtaStatus,
                ConditionNote = pd.ConditionNote
            }).ToListAsync(cancellationToken);

        var purchaseLines = new List<WandaVendorBillLineResponse>();
        foreach (var group in purchaseLinesRaw.GroupBy(x => x.VNo))
        {
            bool first = true;
            foreach (var item in group.OrderBy(x => x.Seq))
            {
                purchaseLines.Add(new WandaVendorBillLineResponse
                {
                    Date = item.Date,
                    VNo = item.VNo,
                    Item = item.Item,
                    UnitId = item.UnitId,
                    UnitTitle = item.UnitTitle,
                    Qty = item.Qty,
                    Rate = item.Rate,
                    AddLess = item.AddLess,
                    Carriage = item.Carriage,
                    Amount = item.Amount,
                    SecQty = item.SecQty,
                    SecRate = item.SecRate,
                    QtyInPack = item.QtyInPack,
                    SecUnitTitle = item.SecUnitTitle,
                    ReceiptDate = first && item.PaymentAmount > 0 ? item.Date : null,
                    ReceiptAmount = first && item.PaymentAmount > 0 ? item.PaymentAmount : null,
                    Imei = item.Imei,
                    Imei2 = item.Imei2,
                    PtaStatus = item.PtaStatus,
                    ConditionNote = item.ConditionNote,
                    TransactionType = "Purchase"
                });
                first = false;
            }
        }

        bool useClearingDate = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase);

        var purchaseRetLines = await (
            from prd in _purchaseRetDetailRepository.GetAll().AsNoTracking()
            join prm in _purchaseRetMasterRepository.GetAll().AsNoTracking()
                on new { prd.VType, prd.VNo } equals new { prm.VType, VNo = prm.VNo }
            where prm.AccountId == filter.Account
                  && prm.VDate >= filter.FromDate && prm.VDate <= filter.ToDate
            orderby prm.VDate, prd.VType, prd.VNo, prd.Seq
            select new WandaVendorBillLineResponse
            {
                Date = prm.VDate,
                VNo = prd.VType + "-" + prd.VNo,
                Item = "[Purchase Return] " + (prd.Item != null ? prd.Item.Title : (prd.ItemId ?? string.Empty)),
                UnitId = prd.UnitId ?? string.Empty,
                UnitTitle = prd.Unit != null ? prd.Unit.Title : (!string.IsNullOrWhiteSpace(prd.UnitId) && unitMap.ContainsKey(prd.UnitId) ? unitMap[prd.UnitId] : (prd.Item != null && prd.Item.DefaultUnit != null ? prd.Item.DefaultUnit.Title : (prd.Item != null && prd.Item.PrimaryUnit != null ? prd.Item.PrimaryUnit.Title : (prd.UnitId ?? string.Empty)))),
                Qty = prd.Qty,
                Rate = prd.Rate,
                AddLess = 0m,
                Carriage = 0m,
                Amount = -(prd.Amount ?? 0m),
                SecQty = prd.SecQty,
                SecRate = prd.SecRate,
                QtyInPack = prd.QtyInPack,
                SecUnitTitle = prd.SecUnit != null ? prd.SecUnit.Title : (!string.IsNullOrWhiteSpace(prd.SecUnitId) && unitMap.ContainsKey(prd.SecUnitId) ? unitMap[prd.SecUnitId] : (prd.Item != null && prd.Item.SecondaryUnit != null ? prd.Item.SecondaryUnit.Title : (prd.SecUnitId ?? string.Empty))),
                ReceiptDate = null,
                ReceiptAmount = null,
                Imei = prd.Imei,
                Imei2 = prd.Imei2,
                TransactionType = "PurchaseReturn"
            }).ToListAsync(cancellationToken);

        var saleLines = await (
            from sd in _saleRepository.GetAll().AsNoTracking()
            join sm in _saleMasterRepository.GetAll().AsNoTracking()
                on new { sd.VType, sd.VNo } equals new { sm.VType, VNo = sm.VNo }
            where sm.AccountId == filter.Account
                  && sm.VDate >= filter.FromDate && sm.VDate <= filter.ToDate
            orderby sm.VDate, sd.VType, sd.VNo, sd.Seq
            select new WandaVendorBillLineResponse
            {
                Date = sm.VDate,
                VNo = sd.VType + "-" + sd.VNo,
                Item = "[Sale] " + (sd.Item != null ? sd.Item.Title : (sd.ItemId ?? string.Empty)),
                UnitId = sd.UnitId ?? string.Empty,
                UnitTitle = sd.Unit != null ? sd.Unit.Title : (!string.IsNullOrWhiteSpace(sd.UnitId) && unitMap.ContainsKey(sd.UnitId) ? unitMap[sd.UnitId] : (sd.Item != null && sd.Item.DefaultUnit != null ? sd.Item.DefaultUnit.Title : (sd.Item != null && sd.Item.PrimaryUnit != null ? sd.Item.PrimaryUnit.Title : (sd.UnitId ?? string.Empty)))),
                Qty = sd.Qty,
                Rate = sd.GrossRate,
                AddLess = 0m,
                Carriage = sd.Carriage,
                Amount = -(sd.Amount),
                SecQty = sd.SecQty,
                SecRate = sd.SecRate,
                QtyInPack = sd.QtyInPack,
                SecUnitTitle = sd.SecUnit != null ? sd.SecUnit.Title : (!string.IsNullOrWhiteSpace(sd.SecUnitId) && unitMap.ContainsKey(sd.SecUnitId) ? unitMap[sd.SecUnitId] : (sd.Item != null && sd.Item.SecondaryUnit != null ? sd.Item.SecondaryUnit.Title : (sd.SecUnitId ?? string.Empty))),
                ReceiptDate = null,
                ReceiptAmount = null,
                Imei = sd.Imei,
                Imei2 = sd.Imei2,
                TransactionType = "Sale"
            }).ToListAsync(cancellationToken);

        var saleRetLines = await (
            from srd in _saleRetDetailRepository.GetAll().AsNoTracking()
            join srm in _saleRetMasterRepository.GetAll().AsNoTracking()
                on new { srd.VType, srd.VNo } equals new { srm.VType, VNo = srm.VNo }
            where srm.AccountId == filter.Account
                  && srm.VDate >= filter.FromDate && srm.VDate <= filter.ToDate
            orderby srm.VDate, srd.VType, srd.VNo, srd.Seq
            select new WandaVendorBillLineResponse
            {
                Date = srm.VDate,
                VNo = srd.VType + "-" + srd.VNo,
                Item = "[Sale Return] " + (srd.Item != null ? srd.Item.Title : (srd.ItemId ?? string.Empty)),
                UnitId = srd.UnitId ?? string.Empty,
                UnitTitle = srd.Unit != null ? srd.Unit.Title : (!string.IsNullOrWhiteSpace(srd.UnitId) && unitMap.ContainsKey(srd.UnitId) ? unitMap[srd.UnitId] : (srd.Item != null && srd.Item.DefaultUnit != null ? srd.Item.DefaultUnit.Title : (srd.Item != null && srd.Item.PrimaryUnit != null ? srd.Item.PrimaryUnit.Title : (srd.UnitId ?? string.Empty)))),
                Qty = srd.Qty,
                Rate = srd.GrossRate ?? 0m,
                AddLess = 0m,
                Carriage = 0m,
                Amount = srd.Amount ?? 0m,
                SecQty = srd.SecQty,
                SecRate = srd.SecRate,
                QtyInPack = srd.QtyInPack,
                SecUnitTitle = srd.SecUnit != null ? srd.SecUnit.Title : (!string.IsNullOrWhiteSpace(srd.SecUnitId) && unitMap.ContainsKey(srd.SecUnitId) ? unitMap[srd.SecUnitId] : (srd.Item != null && srd.Item.SecondaryUnit != null ? srd.Item.SecondaryUnit.Title : (srd.SecUnitId ?? string.Empty))),
                ReceiptDate = null,
                ReceiptAmount = null,
                Imei = srd.Imei,
                Imei2 = srd.Imei2,
                TransactionType = "SaleReturn"
            }).ToListAsync(cancellationToken);

        var standalonePayments = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.DrAccountId == filter.Account
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                        && (x.VType == "PV" || x.VType == "JV"))
            .OrderBy(x => x.VDate)
            .ThenBy(x => x.VType)
            .ThenBy(x => x.VoucherNo)
            .ThenBy(x => x.VSeq)
            .Select(x => new WandaVendorBillLineResponse
            {
                Date = useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate,
                VNo = x.VType + "-" + x.VoucherNo,
                Item = !string.IsNullOrWhiteSpace(x.Remarks) ? x.Remarks : (x.Narration != null ? x.Narration.Title : "Payment Made"),
                UnitId = string.Empty,
                UnitTitle = string.Empty,
                Qty = 0,
                Rate = 0,
                AddLess = 0,
                Carriage = 0,
                Amount = 0,
                ReceiptDate = useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate,
                ReceiptAmount = x.Amount,
                TransactionType = "Payment"
            })
            .ToListAsync(cancellationToken);

        var combinedLines = purchaseLines
            .Concat(purchaseRetLines)
            .Concat(saleLines)
            .Concat(saleRetLines)
            .Concat(standalonePayments);

        var lines = combinedLines
            .OrderBy(x => x.Date)
            .ThenBy(x => x.VNo)
            .ToList();

        var previousBalance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                        && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) < filter.FromDate))
            .Select(x => (x.CrAccountId == filter.Account ? x.Amount : 0m) - (x.DrAccountId == filter.Account ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        var payments = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.DrAccountId == filter.Account
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                        && (x.VType == "PU" || x.VType == "PV" || x.VType == "JV" || x.VType == "CP" || x.VType == "BP"))
            .SumAsync(x => x.Amount, cancellationToken);

        var refunds = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.CrAccountId == filter.Account
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) >= filter.FromDate
                        && (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate
                        && x.VType == "RV")
            .SumAsync(x => x.Amount, cancellationToken);

        var netPayments = payments - refunds;

        var balance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == filter.Account || x.CrAccountId == filter.Account)
                        && (x.VType == "Op" || (useClearingDate ? (x.ClearingDate ?? x.VDate) : x.VDate) <= filter.ToDate))
            .Select(x => (x.CrAccountId == filter.Account ? x.Amount : 0m) - (x.DrAccountId == filter.Account ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        decimal totalPurchases = purchaseLines.Sum(x => x.Amount);
        decimal totalPurchaseReturns = purchaseRetLines.Sum(x => Math.Abs(x.Amount));
        decimal totalSales = saleLines.Sum(x => Math.Abs(x.Amount));
        decimal totalSaleReturns = saleRetLines.Sum(x => x.Amount);
        decimal totalBill = totalPurchases - totalPurchaseReturns - totalSales + totalSaleReturns;

        return new WandaVendorBillResponse
        {
            Lines = lines,
            Summary = new WandaVendorBillSummaryResponse
            {
                PreviousBalance = previousBalance,
                TotalPurchases = totalPurchases,
                TotalPurchaseReturns = totalPurchaseReturns,
                TotalSales = totalSales,
                TotalSaleReturns = totalSaleReturns,
                TotalBill = totalBill,
                Payment = netPayments,
                Balance = balance
            }
        };
    }

    public async Task<byte[]> GetWandaVendorBillPdfAsync(VendorBillFilter filter, CancellationToken cancellationToken)
    {
        var billResponse = await GetWandaVendorBillAsync(filter, cancellationToken);

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var vendor = await (from c in _chartOfAccountRepository.GetAll().AsNoTracking()
                            join sd in _supplierDetailRepository.GetAll().AsNoTracking() on c.Id equals sd.Id into sdj
                            from sd in sdj.DefaultIfEmpty()
                            where c.Id == filter.Account
                            select new
                            {
                                Title = c.Title,
                                Phone = sd != null ? (sd.Phone1 ?? sd.SmsNumber) : null,
                                Address = sd != null ? sd.Address : null
                            }).FirstOrDefaultAsync(cancellationToken);

        var layout = string.Equals(filter.Layout, "Thermal", StringComparison.OrdinalIgnoreCase)
            ? VendorBillPrintLayout.Thermal80mm
            : VendorBillPrintLayout.A4Sheet;

        var header = new VendorBillHeader
        {
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            CompanyAddress = company?.Address,
            CompanyPhone = company?.Phone,
            VendorAccount = filter.Account,
            VendorTitle = vendor?.Title ?? filter.Account,
            VendorPhone = vendor?.Phone,
            VendorAddress = vendor?.Address,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            DateBasis = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase) ? "Clearing Date" : "Voucher Date",
            GeneratedAt = DateTime.Now,
            PreviousBalance = billResponse.Summary.PreviousBalance,
            TotalPurchases = billResponse.Summary.TotalPurchases,
            TotalPurchaseReturns = billResponse.Summary.TotalPurchaseReturns,
            TotalSales = billResponse.Summary.TotalSales,
            TotalSaleReturns = billResponse.Summary.TotalSaleReturns,
            TotalBilling = billResponse.Summary.TotalBill,
            Payment = billResponse.Summary.Payment,
            ClosingBalance = billResponse.Summary.Balance,
            Layout = layout,
            IsWandaLayout = true,
            WithoutBalance = filter.WithoutBalance,
            BaseUrl = filter.BaseUrl
        };

        var doc = new WandaVendorBillDocument(header, billResponse.Lines);
        return doc.GeneratePdf();
    }

    public async Task<byte[]> GetWandaVendorBillBatchPdfAsync(VendorBillBatchFilter filter, CancellationToken cancellationToken)
    {
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var accounts = filter.Accounts ?? new List<string>();
        if (accounts.Count == 0)
        {
            accounts = await _chartOfAccountRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.AccLevel == ChartOfAccountConstants.Levels.Detail && x.Id.StartsWith(ChartOfAccountConstants.Prefixes.VendorBillLegacy))
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);
        }

        var company = await _companyDetailRepository.GetAll().AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var vendorDetails = await (from c in _chartOfAccountRepository.GetAll().AsNoTracking()
                                   join sd in _supplierDetailRepository.GetAll().AsNoTracking() on c.Id equals sd.Id into sdj
                                   from sd in sdj.DefaultIfEmpty()
                                   where accounts.Contains(c.Id)
                                   select new
                                   {
                                       c.Id,
                                       c.Title,
                                       Phone = sd != null ? (sd.Phone1 ?? sd.SmsNumber) : null,
                                       Address = sd != null ? sd.Address : null
                                   }).ToListAsync(cancellationToken);

        var vendorMap = vendorDetails.ToDictionary(x => x.Id, x => x);

        var layout = string.Equals(filter.Layout, "Thermal", StringComparison.OrdinalIgnoreCase)
            ? VendorBillPrintLayout.Thermal80mm
            : VendorBillPrintLayout.A4Sheet;

        var batchList = new List<(VendorBillHeader Header, List<WandaVendorBillLineResponse> Lines)>();

        foreach (var accountId in accounts)
        {
            try
            {
                var billFilter = new VendorBillFilter
                {
                    Account = accountId,
                    FromDate = filter.FromDate,
                    ToDate = filter.ToDate,
                    DateBasis = filter.DateBasis,
                    Layout = filter.Layout,
                    IsWandaLayout = true,
                    WithoutBalance = filter.WithoutBalance
                };

                var billResponse = await GetWandaVendorBillAsync(billFilter, cancellationToken);
                vendorMap.TryGetValue(accountId, out var vInfo);

                var header = new VendorBillHeader
                {
                    CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
                    CompanyAddress = company?.Address,
                    CompanyPhone = company?.Phone,
                    VendorAccount = accountId,
                    VendorTitle = vInfo?.Title ?? accountId,
                    VendorPhone = vInfo?.Phone,
                    VendorAddress = vInfo?.Address,
                    FromDate = filter.FromDate,
                    ToDate = filter.ToDate,
                    DateBasis = string.Equals(filter.DateBasis, "ClearingDate", StringComparison.OrdinalIgnoreCase) ? "Clearing Date" : "Voucher Date",
                    GeneratedAt = DateTime.Now,
                    PreviousBalance = billResponse.Summary.PreviousBalance,
                    TotalPurchases = billResponse.Summary.TotalPurchases,
                    TotalPurchaseReturns = billResponse.Summary.TotalPurchaseReturns,
                    TotalSales = billResponse.Summary.TotalSales,
                    TotalSaleReturns = billResponse.Summary.TotalSaleReturns,
                    TotalBilling = billResponse.Summary.TotalBill,
                    Payment = billResponse.Summary.Payment,
                    ClosingBalance = billResponse.Summary.Balance,
                    Layout = layout,
                    IsWandaLayout = true,
                    WithoutBalance = filter.WithoutBalance,
                    BaseUrl = filter.BaseUrl
                };

                batchList.Add((header, billResponse.Lines));
            }
            catch
            {
                // Skip vendor on query failure
            }
        }

        var batchDoc = new WandaVendorBillBatchDocument(batchList);
        return batchDoc.GeneratePdf();
    }


    public async Task<List<EnvelopeLineResponse>> GetEnvelopeAsync(EnvelopeFilter filter, CancellationToken cancellationToken)
    {
        var accountIds = (filter.Accounts ?? string.Empty)
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (accountIds.Count == 0)
            return new List<EnvelopeLineResponse>();

        var companyName = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .Select(x => x.CompanyName)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        var customers = await (from c in _chartOfAccountRepository.GetAll().AsNoTracking()
                               join cd in _customerDetailRepository.GetAll().AsNoTracking() on c.Id equals cd.Id into cdj
                               from cd in cdj.DefaultIfEmpty()
                               where accountIds.Contains(c.Id)
                               select new EnvelopeLineResponse
                               {
                                   CustomerName = c.Title,
                                   Address = cd != null ? (cd.Address ?? string.Empty) : string.Empty,
                                   Cell = cd != null ? (cd.SmsNumber ?? string.Empty) : string.Empty,
                                   CompanyName = companyName
                               }).ToListAsync(cancellationToken);

        return customers;
    }

    public async Task<SaleBillResponse> GetSaleBillAsync(SaleBillFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.VoucherNo))
            throw new BadRequestException("VoucherNo is required.");

        string vNo = filter.VoucherNo.StartsWith("SL-", StringComparison.OrdinalIgnoreCase)
            ? filter.VoucherNo.Substring(3)
            : filter.VoucherNo;

        var rawLines = await (
            from sd in _saleRepository.GetAll().AsNoTracking()
            where sd.VType == "SL" && (sd.VNo == vNo || sd.VNo == filter.VoucherNo)
            orderby sd.Seq
            select new
            {
                ItemName = sd.Item != null ? sd.Item.Title : string.Empty,
                Qty = sd.Qty,
                UnitId = sd.UnitId ?? string.Empty,
                PrimaryUnitId = sd.Item != null ? (sd.Item.PrimaryUnitId ?? sd.UnitId) : sd.UnitId,
                AdditionalUnits = sd.Item != null ? sd.Item.AdditionalUnits : null,
                UnitTitle = sd.Unit != null ? (sd.Unit.ShortTitle ?? sd.Unit.Title) : (sd.Item != null && sd.Item.DefaultUnit != null ? (sd.Item.DefaultUnit.ShortTitle ?? sd.Item.DefaultUnit.Title) : (sd.Item != null && sd.Item.PrimaryUnit != null ? (sd.Item.PrimaryUnit.ShortTitle ?? sd.Item.PrimaryUnit.Title) : (sd.UnitId ?? string.Empty))),
                Rate = sd.GrossRate,
                GrossRate = sd.GrossRate,
                Disc = sd.Discount,
                Carriage = sd.Carriage,
                TAmount = (sd.Qty * sd.GrossRate) - sd.Discount,
                Imei = sd.Imei
            }).ToListAsync(cancellationToken);

        var primaryUnitIds = rawLines
            .Where(x => string.IsNullOrWhiteSpace(x.AdditionalUnits) && !string.IsNullOrWhiteSpace(x.PrimaryUnitId))
            .Select(x => x.PrimaryUnitId!)
            .Distinct()
            .ToList();

        var subUnits = primaryUnitIds.Count == 0
            ? new List<Unit>()
            : await _unitRepository.GetAll()
                .AsNoTracking()
                .Where(u => u.ParentUnitId != null && u.ConversionRatio > 1m && primaryUnitIds.Contains(u.ParentUnitId))
                .ToListAsync(cancellationToken);

        var lines = rawLines.Select(x =>
        {
            var (displayQty, displayUnit, _) = ItemUnitDisplayHelper.FormatQty(
                x.Qty, x.PrimaryUnitId, x.UnitTitle, x.AdditionalUnits, subUnits);
            return new SaleBillLineResponse
            {
                ItemName = x.ItemName,
                Qty = displayQty,
                UnitId = x.UnitId,
                UnitTitle = displayUnit,
                Rate = x.Rate,
                GrossRate = x.GrossRate,
                Disc = x.Disc,
                Carriage = x.Carriage,
                TAmount = x.TAmount,
                Imei = x.Imei
            };
        }).ToList();

        var master = await _saleMasterRepository.GetAll()
        .AsNoTracking()
        .Where(x => x.VType == "SL" && (x.VNo == vNo || x.VNo == filter.VoucherNo))
        .Select(x => new
        {
            x.VDate,
            x.VTime,
            AccountTitle = x.Account != null ? x.Account.Title : string.Empty,
            NarrationTitle = x.Narration != null ? x.Narration.Title : string.Empty,
            x.Amount,
            x.Discount,
            x.NetAmount,
            x.CashReceipt,
            x.CashBack,
            x.Descr,
            x.Counter,
            x.AccountId
        })
        .FirstOrDefaultAsync(cancellationToken);

        if (master == null)
            return new SaleBillResponse();

        var balance = await _glRepository.GetAll()
        .AsNoTracking()
        .Where(x => (x.DrAccountId == master.AccountId || x.CrAccountId == master.AccountId)
                    && (x.VType == "Op" || x.VDate <= master.VDate))
        .Select(x => (x.DrAccountId == master.AccountId ? x.Amount : 0m) - (x.CrAccountId == master.AccountId ? x.Amount : 0m))
        .SumAsync(cancellationToken);

        var accAddress = await _customerDetailRepository.GetAll()
        .AsNoTracking()
        .Where(x => x.Id == master.AccountId)
        .Select(x => x.Address)
        .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        return new SaleBillResponse
        {
            Lines = lines,
            Header = new SaleBillHeaderResponse
            {
                VDate = master.VDate,
                VTime = master.VTime,
                Title = master.AccountTitle ?? string.Empty,
                Narration = master.NarrationTitle,
                Amount = master.Amount ?? 0m,
                Discount = master.Discount ?? 0m,
                NetAmount = master.NetAmount ?? 0m,
                CashReceipt = master.CashReceipt,
                CashBack = master.CashBack ?? 0m,
                Descr = master.Descr ?? string.Empty,
                Counter = master.Counter,
                Balance = balance
            },
            AccAddress = accAddress
        };
    }

    public async Task<byte[]> GetSaleBillPdfAsync(SaleBillFilter filter, CancellationToken cancellationToken)
    {
        var billResponse = await GetSaleBillAsync(filter, cancellationToken);
        if (billResponse == null || billResponse.Header == null)
            throw new NotFoundException($"Sale bill #{filter.VoucherNo} was not found.");

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var settings = await _settingRepository.GetAll()
            .AsNoTracking()
            .Where(s => s.Key.StartsWith("Bill."))
            .ToDictionaryAsync(s => s.Key, s => s.Value, cancellationToken);

        bool qrEnabled = filter.QrEnabled ?? (settings.TryGetValue("Bill.QrPayment.Enabled", out var qe) && string.Equals(qe, "true", StringComparison.OrdinalIgnoreCase));
        string qrTitle = settings.TryGetValue("Bill.QrPayment.AccountTitle", out var qt) ? (qt ?? string.Empty) : string.Empty;
        string qrAcc = settings.TryGetValue("Bill.QrPayment.AccountNumber", out var qa) ? (qa ?? string.Empty) : string.Empty;
        string qrBank = settings.TryGetValue("Bill.QrPayment.BankName", out var qb) ? (qb ?? string.Empty) : string.Empty;
        string thankYou = settings.TryGetValue("Bill.ThankYouMessage", out var ty) ? (ty ?? "Thank you for your business!") : "Thank you for your business!";

        string defaultFormat = settings.TryGetValue("Bill.DefaultFormat", out var df) ? (df ?? "Thermal") : "Thermal";
        string targetLayout = !string.IsNullOrWhiteSpace(filter.Layout) ? filter.Layout : defaultFormat;

        SaleReceiptPrintLayout layout = SaleReceiptPrintLayout.Thermal80mm;
        if (targetLayout.IndexOf("A4", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            layout = SaleReceiptPrintLayout.A4Sheet;
        }
        else if (targetLayout.IndexOf("A5", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            layout = SaleReceiptPrintLayout.A5Sheet;
        }

        string rawVoucher = filter.VoucherNo.StartsWith("SL-", StringComparison.OrdinalIgnoreCase)
            ? filter.VoucherNo[3..]
            : filter.VoucherNo;
        string cleanVoucher = $"SL-{rawVoucher}";

        var salePaymentRows = await _salePaymentRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VType == "SL" && x.VNo == rawVoucher)
            .OrderBy(x => x.Seq)
            .Select(x => new
            {
                x.AccountId,
                AccountTitle = x.Account != null ? x.Account.Title : x.AccountId,
                x.Amount,
                x.Reference
            })
            .ToListAsync(cancellationToken);

        List<SaleReceiptPaymentLine>? receiptPayments = null;
        if (salePaymentRows.Count > 0)
        {
            var cbDefaults = await _defaultAccountRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.Title == ChartOfAccountConstants.DefaultAccountTitles.Cash
                         || x.Title == ChartOfAccountConstants.DefaultAccountTitles.Bank
                         || x.Title == ChartOfAccountConstants.DefaultAccountTitles.Banks)
                .Select(x => x.MapAccountId ?? x.AccountId)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToListAsync(cancellationToken);

            var cbPrefixes = new List<string>();
            foreach (var pref in cbDefaults)
            {
                var acc = await _chartOfAccountRepository.GetByIdAsync(pref!, cancellationToken);
                if (acc != null && acc.AccLevel == ChartOfAccountConstants.Levels.Detail && !string.IsNullOrWhiteSpace(acc.ParentId))
                    cbPrefixes.Add(acc.ParentId);
                else
                    cbPrefixes.Add(pref!);
            }
            if (cbPrefixes.Count == 0)
                cbPrefixes.Add(ChartOfAccountConstants.Prefixes.CashBanks);

            receiptPayments = salePaymentRows.Select(p => new SaleReceiptPaymentLine
            {
                AccountTitle = p.AccountTitle,
                Amount = p.Amount,
                IsPartyTransfer = !cbPrefixes.Any(pref => p.AccountId.StartsWith(pref, StringComparison.Ordinal)),
                Reference = p.Reference
            }).ToList();
        }

        DateTime receiptDate = DateTime.Now;
        if (billResponse.Header.VDate != default)
        {
            var date = billResponse.Header.VDate;
            var time = billResponse.Header.VTime ?? new TimeOnly(12, 0);
            receiptDate = date.ToDateTime(time);
        }

        var header = new SaleReceiptHeader
        {
            VoucherNo = cleanVoucher,
            Date = receiptDate,
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            CompanyAddress = company?.Address,
            CompanyPhone = company?.Phone,
            CustomerName = !string.IsNullOrWhiteSpace(billResponse.Header.Title) ? billResponse.Header.Title : "Walk-in Customer",
            CustomerAddress = billResponse.AccAddress,
            Narration = billResponse.Header.Narration,
            Description = billResponse.Header.Descr,
            Counter = billResponse.Header.Counter,
            ThankyouLine = thankYou,
            GrossTotal = billResponse.Header.Amount,
            TotalDiscount = billResponse.Header.Discount,
            NetAmount = billResponse.Header.NetAmount,
            CashReceipt = billResponse.Header.CashReceipt,
            CashBack = billResponse.Header.CashBack,
            Balance = billResponse.Header.Balance,
            IsDuplicate = filter.IsDuplicate ?? false,
            Payments = receiptPayments,
            Layout = layout,
            QrPayment = new QrPaymentInfo
            {
                IsEnabled = qrEnabled,
                AccountTitle = qrTitle,
                AccountNumber = qrAcc,
                BankName = qrBank
            }
        };

        var lines = (billResponse.Lines ?? new List<SaleBillLineResponse>())
            .Select((l, idx) => new SaleReceiptLine
            {
                Seq = idx + 1,
                Item = l.ItemName,
                Unit = l.UnitTitle,
                Qty = l.Qty,
                Rate = l.Rate,
                GrossRate = l.GrossRate,
                Discount = l.Disc,
                Carriage = l.Carriage,
                Amount = l.TAmount,
                Imei = l.Imei
            })
            .ToList();

        var document = new SaleReceiptDocument(header, lines);
        return document.GeneratePdf();
    }

    public async Task<PurchaseBillResponse> GetPurchaseBillAsync(PurchaseBillFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.VoucherNo))
            throw new BadRequestException("VoucherNo is required.");

        var rawLines = await (
            from pd in _purchaseDetailRepository.GetAll().AsNoTracking()
            where pd.VType == "PU" && pd.VNo == filter.VoucherNo
            orderby pd.Seq
            select new
            {
                ItemName = pd.Item != null ? pd.Item.Title : string.Empty,
                Qty = pd.Qty,
                QtyInPack = pd.QtyInPack ?? 0m,
                UnitId = pd.UnitId ?? string.Empty,
                PrimaryUnitId = pd.Item != null ? (pd.Item.PrimaryUnitId ?? pd.UnitId) : pd.UnitId,
                AdditionalUnits = pd.Item != null ? pd.Item.AdditionalUnits : null,
                UnitTitle = pd.Unit != null ? (pd.Unit.ShortTitle ?? pd.Unit.Title) : (pd.Item != null && pd.Item.DefaultUnit != null ? (pd.Item.DefaultUnit.ShortTitle ?? pd.Item.DefaultUnit.Title) : (pd.Item != null && pd.Item.PrimaryUnit != null ? (pd.Item.PrimaryUnit.ShortTitle ?? pd.Item.PrimaryUnit.Title) : (pd.UnitId ?? string.Empty))),
                Rate = pd.Rate,
                TAmount = pd.Qty * pd.Rate
            }).ToListAsync(cancellationToken);

        var primaryUnitIds = rawLines
            .Where(x => string.IsNullOrWhiteSpace(x.AdditionalUnits) && !string.IsNullOrWhiteSpace(x.PrimaryUnitId))
            .Select(x => x.PrimaryUnitId!)
            .Distinct()
            .ToList();

        var subUnits = primaryUnitIds.Count == 0
            ? new List<Unit>()
            : await _unitRepository.GetAll()
                .AsNoTracking()
                .Where(u => u.ParentUnitId != null && u.ConversionRatio > 1m && primaryUnitIds.Contains(u.ParentUnitId))
                .ToListAsync(cancellationToken);

        var lines = rawLines.Select(x =>
        {
            var (displayQty, displayUnit, _) = ItemUnitDisplayHelper.FormatQty(
                x.Qty, x.PrimaryUnitId, x.UnitTitle, x.AdditionalUnits, subUnits);
            return new PurchaseBillLineResponse
            {
                ItemName = x.ItemName,
                Qty = displayQty,
                QtyInPack = x.QtyInPack,
                UnitId = x.UnitId,
                UnitTitle = displayUnit,
                Rate = x.Rate,
                TAmount = x.TAmount
            };
        }).ToList();

        var master = await _purchaseMasterRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VType == "PU" && x.VNo == filter.VoucherNo)
            .Select(x => new
            {
                x.VDate,
                AccountTitle = x.Account != null ? x.Account.Title : string.Empty,
                x.Amount,
                x.AccountId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (master == null)
            return new PurchaseBillResponse();

        var accAddress = await _supplierDetailRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.Id == master.AccountId)
            .Select(x => x.Address)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        return new PurchaseBillResponse
        {
            Lines = lines,
            Header = new PurchaseBillHeaderResponse
            {
                VDate = master.VDate,
                Title = master.AccountTitle ?? string.Empty,
                Amount = master.Amount ?? 0m,
                Discount = 0m,
                NetAmount = master.Amount ?? 0m
            },
            AccAddress = accAddress
        };
    }

    public async Task<PurchaseBillResponse> GetPurchaseRetBillAsync(PurchaseBillFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.VoucherNo))
            throw new BadRequestException("VoucherNo is required.");

        var rawLines = await (
            from pd in _purchaseRetDetailRepository.GetAll().AsNoTracking()
            where pd.VType == "PR" && pd.VNo == filter.VoucherNo
            orderby pd.Seq
            select new
            {
                ItemName = pd.Item != null ? pd.Item.Title : string.Empty,
                Qty = pd.Qty,
                QtyInPack = pd.QtyInPack ?? 0m,
                UnitId = pd.UnitId ?? string.Empty,
                PrimaryUnitId = pd.Item != null ? (pd.Item.PrimaryUnitId ?? pd.UnitId) : pd.UnitId,
                AdditionalUnits = pd.Item != null ? pd.Item.AdditionalUnits : null,
                UnitTitle = pd.Unit != null ? (pd.Unit.ShortTitle ?? pd.Unit.Title) : (pd.Item != null && pd.Item.DefaultUnit != null ? (pd.Item.DefaultUnit.ShortTitle ?? pd.Item.DefaultUnit.Title) : (pd.Item != null && pd.Item.PrimaryUnit != null ? (pd.Item.PrimaryUnit.ShortTitle ?? pd.Item.PrimaryUnit.Title) : (pd.UnitId ?? string.Empty))),
                Rate = pd.Rate,
                TAmount = pd.Qty * pd.Rate
            }).ToListAsync(cancellationToken);

        var primaryUnitIds = rawLines
            .Where(x => string.IsNullOrWhiteSpace(x.AdditionalUnits) && !string.IsNullOrWhiteSpace(x.PrimaryUnitId))
            .Select(x => x.PrimaryUnitId!)
            .Distinct()
            .ToList();

        var subUnits = primaryUnitIds.Count == 0
            ? new List<Unit>()
            : await _unitRepository.GetAll()
                .AsNoTracking()
                .Where(u => u.ParentUnitId != null && u.ConversionRatio > 1m && primaryUnitIds.Contains(u.ParentUnitId))
                .ToListAsync(cancellationToken);

        var lines = rawLines.Select(x =>
        {
            var (displayQty, displayUnit, _) = ItemUnitDisplayHelper.FormatQty(
                x.Qty, x.PrimaryUnitId, x.UnitTitle, x.AdditionalUnits, subUnits);
            return new PurchaseBillLineResponse
            {
                ItemName = x.ItemName,
                Qty = displayQty,
                QtyInPack = x.QtyInPack,
                UnitId = x.UnitId,
                UnitTitle = displayUnit,
                Rate = x.Rate,
                TAmount = x.TAmount
            };
        }).ToList();

        var master = await _purchaseRetMasterRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VType == "PR" && x.VNo == filter.VoucherNo)
            .Select(x => new
            {
                x.VDate,
                AccountTitle = x.Account != null ? x.Account.Title : string.Empty,
                x.Amount,
                x.AccountId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (master == null)
            return new PurchaseBillResponse();

        var accAddress = await _supplierDetailRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.Id == master.AccountId)
            .Select(x => x.Address)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;

        return new PurchaseBillResponse
        {
            Lines = lines,
            Header = new PurchaseBillHeaderResponse
            {
                VDate = master.VDate,
                Title = master.AccountTitle ?? string.Empty,
                Amount = master.Amount ?? 0m,
                Discount = 0m,
                NetAmount = master.Amount ?? 0m
            },
            AccAddress = accAddress
        };
    }

    public async Task<SaleRetBillResponse> GetSaleRetBillAsync(SaleRetBillFilter filter, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(filter.VoucherNo))
            throw new BadRequestException("VoucherNo is required.");

        var rawLines = await (
            from sd in _saleRetDetailRepository.GetAll().AsNoTracking()
            where sd.VType == "SR" && sd.VNo == filter.VoucherNo
            orderby sd.Seq
            select new
            {
                ItemName = sd.Item != null ? sd.Item.Title : string.Empty,
                Qty = sd.Qty,
                QtyInPack = sd.QtyInPack ?? 0m,
                UnitId = sd.UnitId ?? string.Empty,
                PrimaryUnitId = sd.Item != null ? (sd.Item.PrimaryUnitId ?? sd.UnitId) : sd.UnitId,
                AdditionalUnits = sd.Item != null ? sd.Item.AdditionalUnits : null,
                UnitTitle = sd.Unit != null ? (sd.Unit.ShortTitle ?? sd.Unit.Title) : (sd.Item != null && sd.Item.DefaultUnit != null ? (sd.Item.DefaultUnit.ShortTitle ?? sd.Item.DefaultUnit.Title) : (sd.Item != null && sd.Item.PrimaryUnit != null ? (sd.Item.PrimaryUnit.ShortTitle ?? sd.Item.PrimaryUnit.Title) : (sd.UnitId ?? string.Empty))),
                Rate = sd.GrossRate ?? 0m,
                GrossRate = sd.GrossRate ?? 0m,
                TAmount = (sd.Qty * (sd.GrossRate ?? 0m)) - (sd.Discount ?? 0m)
            }).ToListAsync(cancellationToken);

        var primaryUnitIds = rawLines
            .Where(x => string.IsNullOrWhiteSpace(x.AdditionalUnits) && !string.IsNullOrWhiteSpace(x.PrimaryUnitId))
            .Select(x => x.PrimaryUnitId!)
            .Distinct()
            .ToList();

        var subUnits = primaryUnitIds.Count == 0
            ? new List<Unit>()
            : await _unitRepository.GetAll()
                .AsNoTracking()
                .Where(u => u.ParentUnitId != null && u.ConversionRatio > 1m && primaryUnitIds.Contains(u.ParentUnitId))
                .ToListAsync(cancellationToken);

        var lines = rawLines.Select(x =>
        {
            var (displayQty, displayUnit, _) = ItemUnitDisplayHelper.FormatQty(
                x.Qty, x.PrimaryUnitId, x.UnitTitle, x.AdditionalUnits, subUnits);
            return new SaleRetBillLineResponse
            {
                ItemName = x.ItemName,
                Qty = displayQty,
                QtyInPack = x.QtyInPack,
                UnitId = x.UnitId,
                UnitTitle = displayUnit,
                Rate = x.Rate,
                GrossRate = x.GrossRate,
                TAmount = x.TAmount
            };
        }).ToList();

        var master = await _saleRetMasterRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VType == "SR" && x.VNo == filter.VoucherNo)
            .Select(x => new
            {
                x.VDate,
                AccountTitle = x.Account != null ? x.Account.Title : string.Empty,
                x.Amount,
                x.Discount,
                x.NetAmount,
                x.CashReceipt,
                x.CashBack,
                x.Descr,
                x.AccountId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (master == null)
            return new SaleRetBillResponse();

        var balance = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => (x.DrAccountId == master.AccountId || x.CrAccountId == master.AccountId)
                        && (x.VType == "Op" || x.VDate <= master.VDate))
            .Select(x => (x.DrAccountId == master.AccountId ? x.Amount : 0m) - (x.CrAccountId == master.AccountId ? x.Amount : 0m))
            .SumAsync(cancellationToken);

        var accAddress = await _vendorApiAddressLookup(master.AccountId, cancellationToken);

        return new SaleRetBillResponse
        {
            Lines = lines,
            Header = new SaleRetBillHeaderResponse
            {
                VDate = master.VDate,
                Title = master.AccountTitle ?? string.Empty,
                Amount = master.Amount ?? 0m,
                Discount = master.Discount ?? 0m,
                NetAmount = master.NetAmount ?? 0m,
                CashReceipt = master.CashReceipt,
                CashBack = master.CashBack ?? 0m,
                Descr = master.Descr ?? string.Empty,
                Balance = balance
            },
            AccAddress = accAddress
        };
    }

    private async Task<string> _vendorApiAddressLookup(string accountId, CancellationToken cancellationToken)
    {
        return await _supplierDetailRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.Id == accountId)
            .Select(x => x.Address)
            .FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
    }

    public async Task<PurchaseSupplyComparisonResponse> GetPurchaseSupplyComparisonAsync(PurchaseSupplyComparisonFilter filter, CancellationToken cancellationToken)
    {
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        // 1. Fetch Purchase transactions in date range
        var purchaseQuery = from pd in _purchaseDetailRepository.GetAll().AsNoTracking()
                            join pm in _purchaseMasterRepository.GetAll().AsNoTracking()
                                on new { pd.VType, pd.VNo } equals new { pm.VType, VNo = pm.VNo }
                            where pm.VDate >= filter.FromDate && pm.VDate <= filter.ToDate
                                  && pm.VType == "PU"
                            select new
                            {
                                pm.VDate,
                                pd.ItemId,
                                ItemTitle = pd.Item != null ? pd.Item.Title : string.Empty,
                                UnitTitle = pd.Unit != null ? pd.Unit.Title : (pd.Item != null && pd.Item.PrimaryUnit != null ? pd.Item.PrimaryUnit.Title : string.Empty),
                                pd.Qty,
                                pd.Rate,
                                pd.AddLess,
                                Amount = pd.Amount ?? 0m
                            };

        if (!string.IsNullOrWhiteSpace(filter.ItemId))
        {
            purchaseQuery = purchaseQuery.Where(x => x.ItemId == filter.ItemId);
        }

        var purchases = await purchaseQuery.ToListAsync(cancellationToken);

        // 2. Fetch Sale Supply transactions in date range
        var supplyQuery = from ssd in _saleSupplyDetailRepository.GetAll().AsNoTracking()
                          join ssm in _saleSupplyMasterRepository.GetAll().AsNoTracking()
                              on new { ssd.VType, ssd.VNo } equals new { ssm.VType, VNo = ssm.VNo }
                          where ssm.VDate >= filter.FromDate && ssm.VDate <= filter.ToDate
                                && (ssm.VType == "SP" || ssm.VType == "SS")
                          select new
                          {
                              ssm.VDate,
                              ssm.ItemId,
                              ItemTitle = ssm.Item != null ? ssm.Item.Title : string.Empty,
                              UnitTitle = ssm.Item != null && ssm.Item.PrimaryUnit != null ? ssm.Item.PrimaryUnit.Title : string.Empty,
                              ssd.Qty,
                              GrossRate = ssd.GrossRate,
                              Discount = ssd.Discount,
                              AddLess = ssd.AddLess,
                              Amount = ssd.Amount
                          };

        if (!string.IsNullOrWhiteSpace(filter.ItemId))
        {
            supplyQuery = supplyQuery.Where(x => x.ItemId == filter.ItemId);
        }

        var supplies = await supplyQuery.ToListAsync(cancellationToken);

        // 3. Fetch regular Sale transactions (if any) in date range
        var regularSaleQuery = from sd in _saleRepository.GetAll().AsNoTracking()
                               join sm in _saleMasterRepository.GetAll().AsNoTracking()
                                   on new { sd.VType, sd.VNo } equals new { sm.VType, VNo = sm.VNo }
                               where sm.VDate >= filter.FromDate && sm.VDate <= filter.ToDate
                                     && sm.VType == "SL"
                               select new
                               {
                                   sm.VDate,
                                   sd.ItemId,
                                   ItemTitle = sd.Item != null ? sd.Item.Title : string.Empty,
                                   UnitTitle = sd.Unit != null ? sd.Unit.Title : (sd.Item != null && sd.Item.PrimaryUnit != null ? sd.Item.PrimaryUnit.Title : string.Empty),
                                   sd.Qty,
                                   GrossRate = sd.GrossRate,
                                   Discount = sd.Discount,
                                   Amount = sd.Amount
                               };

        if (!string.IsNullOrWhiteSpace(filter.ItemId))
        {
            regularSaleQuery = regularSaleQuery.Where(x => x.ItemId == filter.ItemId);
        }

        var regularSales = await regularSaleQuery.ToListAsync(cancellationToken);

        // Resolve item title and unit
        var itemTitle = "All Items";
        var unitTitle = string.Empty;
        if (!string.IsNullOrWhiteSpace(filter.ItemId))
        {
            itemTitle = purchases.FirstOrDefault(x => !string.IsNullOrEmpty(x.ItemTitle))?.ItemTitle
                        ?? supplies.FirstOrDefault(x => !string.IsNullOrEmpty(x.ItemTitle))?.ItemTitle
                        ?? regularSales.FirstOrDefault(x => !string.IsNullOrEmpty(x.ItemTitle))?.ItemTitle
                        ?? filter.ItemId;

            unitTitle = purchases.FirstOrDefault(x => !string.IsNullOrEmpty(x.UnitTitle))?.UnitTitle
                        ?? supplies.FirstOrDefault(x => !string.IsNullOrEmpty(x.UnitTitle))?.UnitTitle
                        ?? regularSales.FirstOrDefault(x => !string.IsNullOrEmpty(x.UnitTitle))?.UnitTitle
                        ?? string.Empty;
        }

        // Generate daily lines
        var lines = new List<PurchaseSupplyComparisonLineResponse>();
        var currentDate = filter.FromDate;

        while (currentDate <= filter.ToDate)
        {
            var dayPurchases = purchases.Where(x => x.VDate == currentDate).ToList();
            var daySupplies = supplies.Where(x => x.VDate == currentDate).ToList();
            var dayRegularSales = regularSales.Where(x => x.VDate == currentDate).ToList();

            var pQty = dayPurchases.Sum(x => x.Qty);
            var pAmount = dayPurchases.Sum(x => x.Amount);
            var pAvgRate = pQty > 0 ? Math.Round(pAmount / pQty, 2) : 0m;

            var sQty = daySupplies.Sum(x => x.Qty);
            var sAmount = daySupplies.Sum(x => x.Amount);
            var sAvgRate = sQty > 0 ? Math.Round(sAmount / sQty, 2) : 0m;

            var regSaleQty = dayRegularSales.Sum(x => x.Qty);
            var regSaleAmount = dayRegularSales.Sum(x => x.Amount);

            var totalDispatchedQty = sQty + regSaleQty;
            var diffQty = pQty - sQty;
            var diffAmount = sAmount - pAmount;
            var netDiffQty = pQty - totalDispatchedQty;

            string status;
            if (pQty == totalDispatchedQty)
                status = "Equal";
            else if (pQty > totalDispatchedQty)
                status = "Surplus";
            else
                status = "Shortage";

            lines.Add(new PurchaseSupplyComparisonLineResponse
            {
                Date = currentDate,
                DayName = currentDate.DayOfWeek.ToString(),
                PurchaseQty = pQty,
                PurchaseAvgRate = pAvgRate,
                PurchaseAmount = pAmount,
                SupplyQty = sQty,
                SupplyAvgRate = sAvgRate,
                SupplyAmount = sAmount,
                RegularSaleQty = regSaleQty,
                RegularSaleAmount = regSaleAmount,
                TotalDispatchedQty = totalDispatchedQty,
                DiffQty = diffQty,
                DiffAmount = diffAmount,
                NetDiffQty = netDiffQty,
                Status = status
            });

            currentDate = currentDate.AddDays(1);
        }

        var totalPurchaseQty = lines.Sum(x => x.PurchaseQty);
        var totalPurchaseAmount = lines.Sum(x => x.PurchaseAmount);
        var avgPurchaseRate = totalPurchaseQty > 0 ? Math.Round(totalPurchaseAmount / totalPurchaseQty, 2) : 0m;

        var totalSupplyQty = lines.Sum(x => x.SupplyQty);
        var totalSupplyAmount = lines.Sum(x => x.SupplyAmount);
        var avgSupplyRate = totalSupplyQty > 0 ? Math.Round(totalSupplyAmount / totalSupplyQty, 2) : 0m;

        var totalRegSaleQty = lines.Sum(x => x.RegularSaleQty);
        var totalRegSaleAmount = lines.Sum(x => x.RegularSaleAmount);
        var totalDispatched = lines.Sum(x => x.TotalDispatchedQty);

        var summary = new PurchaseSupplyComparisonSummaryResponse
        {
            TotalPurchaseQty = totalPurchaseQty,
            TotalPurchaseAmount = totalPurchaseAmount,
            AvgPurchaseRate = avgPurchaseRate,
            TotalSupplyQty = totalSupplyQty,
            TotalSupplyAmount = totalSupplyAmount,
            AvgSupplyRate = avgSupplyRate,
            TotalRegularSaleQty = totalRegSaleQty,
            TotalRegularSaleAmount = totalRegSaleAmount,
            TotalDispatchedQty = totalDispatched,
            TotalDiffQty = totalPurchaseQty - totalSupplyQty,
            TotalDiffAmount = totalSupplyAmount - totalPurchaseAmount,
            TotalNetDiffQty = totalPurchaseQty - totalDispatched
        };

        return new PurchaseSupplyComparisonResponse
        {
            ItemTitle = itemTitle,
            UnitTitle = unitTitle,
            Lines = lines,
            Summary = summary
        };
    }

    public async Task<byte[]> GetPurchaseSupplyComparisonPdfAsync(PurchaseSupplyComparisonFilter filter, CancellationToken cancellationToken)
    {
        var response = await GetPurchaseSupplyComparisonAsync(filter, cancellationToken);

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var header = new PurchaseSupplyComparisonHeader
        {
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            CompanyAddress = company?.Address,
            CompanyPhone = company?.Phone,
            ItemTitle = response.ItemTitle,
            UnitTitle = response.UnitTitle,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            GeneratedAt = DateTime.Now,
            Summary = response.Summary
        };

        var document = new PurchaseSupplyComparisonDocument(header, response.Lines);
        return document.GeneratePdf();
    }

    public async Task<CustomerBalanceRecoveryResponse> GetCustomerBalanceRecoveryAsync(CustomerBalanceRecoveryFilter filter, CancellationToken cancellationToken)
    {
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        bool useClearingDate = !string.Equals(filter.DateBasis, "VoucherDate", StringComparison.OrdinalIgnoreCase);

        // 1. Get Customer Account Prefix from DefaultAccount ("Customers")
        var defaultAccount = await _defaultAccountRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.Title == "Customers")
            .Select(x => new { x.AccountId, x.MapAccountId })
            .FirstOrDefaultAsync(cancellationToken);

        var prefix = defaultAccount?.MapAccountId ?? defaultAccount?.AccountId;
        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new NotFoundException("Default account mapping for 'Customers' is not configured.");
        }

        // 2. Query ChartOfAccount for all Level 5 Customer Accounts
        var accountsQuery = _chartOfAccountRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.AccLevel == 5 && x.Id.StartsWith(prefix));

        if (!string.IsNullOrWhiteSpace(filter.CustomerAccountId))
        {
            accountsQuery = accountsQuery.Where(x => x.Id == filter.CustomerAccountId);
        }

        var accounts = await accountsQuery
            .OrderBy(x => x.Id)
            .Select(x => new { x.Id, x.Title })
            .ToListAsync(cancellationToken);

        if (accounts.Count == 0)
        {
            return new CustomerBalanceRecoveryResponse();
        }

        var accountIds = accounts.Select(x => x.Id).ToList();

        // 3. Left join with CustomerDetail for phone and address
        var customerDetails = await _customerDetailRepository.GetAll()
            .AsNoTracking()
            .Where(x => accountIds.Contains(x.Id))
            .Select(x => new
            {
                x.Id,
                Phone = x.Phone1 ?? x.Phone2 ?? x.SmsNumber,
                x.Address
            })
            .ToListAsync(cancellationToken);

        var detailMap = new Dictionary<string, (string? Phone, string? Address)>(StringComparer.OrdinalIgnoreCase);
        foreach (var d in customerDetails)
        {
            if (!string.IsNullOrWhiteSpace(d.Id) && !detailMap.ContainsKey(d.Id))
            {
                detailMap[d.Id] = (d.Phone, d.Address);
            }
        }

        // 4. Fetch GL entries for these customer accounts
        var glEntries = await _glRepository.GetAll()
            .AsNoTracking()
            .Where(x => accountIds.Contains(x.DrAccountId!) || accountIds.Contains(x.CrAccountId!))
            .Select(x => new
            {
                x.DrAccountId,
                x.CrAccountId,
                x.Amount,
                x.VType,
                x.VDate,
                x.ClearingDate
            })
            .ToListAsync(cancellationToken);

        var prevBalanceMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var currentBillingMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var recoveryMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        foreach (var gl in glEntries)
        {
            var effectiveDate = useClearingDate ? (gl.ClearingDate ?? gl.VDate) : gl.VDate;

            // A. Previous / Opening Balance
            if (gl.VType == "Op" || effectiveDate < filter.FromDate)
            {
                if (!string.IsNullOrWhiteSpace(gl.DrAccountId) && accountIds.Contains(gl.DrAccountId))
                {
                    prevBalanceMap.TryGetValue(gl.DrAccountId, out var cur);
                    prevBalanceMap[gl.DrAccountId] = cur + gl.Amount;
                }

                if (!string.IsNullOrWhiteSpace(gl.CrAccountId) && accountIds.Contains(gl.CrAccountId))
                {
                    prevBalanceMap.TryGetValue(gl.CrAccountId, out var cur);
                    prevBalanceMap[gl.CrAccountId] = cur - gl.Amount;
                }
            }
            // B. Current Period Activity
            else if (effectiveDate >= filter.FromDate && effectiveDate <= filter.ToDate)
            {
                if (!string.IsNullOrWhiteSpace(gl.DrAccountId) && accountIds.Contains(gl.DrAccountId))
                {
                    currentBillingMap.TryGetValue(gl.DrAccountId, out var cur);
                    currentBillingMap[gl.DrAccountId] = cur + gl.Amount;
                }

                if (!string.IsNullOrWhiteSpace(gl.CrAccountId) && accountIds.Contains(gl.CrAccountId))
                {
                    recoveryMap.TryGetValue(gl.CrAccountId, out var cur);
                    recoveryMap[gl.CrAccountId] = cur + gl.Amount;
                }
            }
        }

        // 5. Build Customer Lines
        var lines = new List<CustomerBalanceRecoveryLineResponse>();

        foreach (var acc in accounts)
        {
            var prevBalance = prevBalanceMap.GetValueOrDefault(acc.Id, 0m);
            var currentBilling = currentBillingMap.GetValueOrDefault(acc.Id, 0m);
            var totalDue = prevBalance + currentBilling;
            var recovery = recoveryMap.GetValueOrDefault(acc.Id, 0m);
            var discount = 0m;
            var closingBalance = totalDue - recovery - discount;

            var recoveryPercentage = totalDue > 0
                ? Math.Round(Math.Min(100m, Math.Max(0m, (recovery / totalDue) * 100m)), 1)
                : (closingBalance <= 0 && recovery > 0 ? 100m : 0m);

            string status;
            if (closingBalance == 0m && (totalDue > 0 || recovery > 0))
                status = "Cleared";
            else if (closingBalance < 0m)
                status = "Advance";
            else if (recovery > 0m && closingBalance > 0m)
                status = "Partial";
            else if (recovery == 0m && totalDue > 0m)
                status = "Unpaid";
            else
                status = "Cleared";

            detailMap.TryGetValue(acc.Id, out var det);

            lines.Add(new CustomerBalanceRecoveryLineResponse
            {
                CustomerAccountId = acc.Id,
                CustomerTitle = !string.IsNullOrWhiteSpace(acc.Title) ? acc.Title : acc.Id,
                Phone = det.Phone,
                Address = det.Address,
                PreviousBalance = prevBalance,
                CurrentBilling = currentBilling,
                TotalDue = totalDue,
                RecoveryAmount = recovery,
                Discount = discount,
                ClosingBalance = closingBalance,
                RecoveryPercentage = recoveryPercentage,
                Status = status
            });
        }

        // 6. Apply Balance Filter
        if (string.Equals(filter.BalanceFilter, "OutstandingOnly", StringComparison.OrdinalIgnoreCase))
        {
            lines = lines.Where(x => x.ClosingBalance > 0).ToList();
        }
        else if (string.Equals(filter.BalanceFilter, "ClearedOnly", StringComparison.OrdinalIgnoreCase))
        {
            lines = lines.Where(x => x.ClosingBalance <= 0).ToList();
        }
        else if (string.Equals(filter.BalanceFilter, "UnpaidOnly", StringComparison.OrdinalIgnoreCase))
        {
            lines = lines.Where(x => x.RecoveryAmount == 0 && x.TotalDue > 0).ToList();
        }

        lines = lines.OrderBy(x => x.CustomerTitle).ToList();

        var summary = new CustomerBalanceRecoverySummaryResponse
        {
            TotalCustomers = lines.Count,
            TotalPreviousBalance = lines.Sum(x => x.PreviousBalance),
            TotalCurrentBilling = lines.Sum(x => x.CurrentBilling),
            TotalDue = lines.Sum(x => x.TotalDue),
            TotalRecovery = lines.Sum(x => x.RecoveryAmount),
            TotalDiscount = lines.Sum(x => x.Discount),
            TotalClosingBalance = lines.Sum(x => x.ClosingBalance),
            OverallRecoveryRate = lines.Sum(x => x.TotalDue) > 0
                ? Math.Round(Math.Min(100m, Math.Max(0m, (lines.Sum(x => x.RecoveryAmount) / lines.Sum(x => x.TotalDue)) * 100m)), 1)
                : 0m
        };

        return new CustomerBalanceRecoveryResponse
        {
            Lines = lines,
            Summary = summary
        };
    }

    public async Task<byte[]> GetCustomerBalanceRecoveryPdfAsync(CustomerBalanceRecoveryFilter filter, CancellationToken cancellationToken)
    {
        var response = await GetCustomerBalanceRecoveryAsync(filter, cancellationToken);

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var header = new CustomerBalanceRecoveryHeader
        {
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            CompanyAddress = company?.Address,
            CompanyPhone = company?.Phone,
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            DateBasis = filter.DateBasis == "VoucherDate" ? "Voucher Date" : "Clearing Date",
            BalanceFilter = filter.BalanceFilter ?? "All",
            GeneratedAt = DateTime.Now,
            Summary = response.Summary
        };

        var document = new CustomerBalanceRecoveryDocument(header, response.Lines);
        return document.GeneratePdf();
    }
    /// <summary>
    /// Computes accurate FIFO inventory valuation as of a specific date.
    /// For current/future dates, uses the indexed RemainingQty directly (O(1)).
    /// For historical dates, computes remaining batch quantities using TransactionFifoMapping.
    /// </summary>
    private async Task<decimal> GetFifoStockValuationAsync(DateOnly asOfDate, CancellationToken cancellationToken)
    {
        var dirtyValuationItemIds = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => !string.IsNullOrWhiteSpace(x.ItemId)
                     && (x.VDate <= asOfDate || x.VType == "Op")
                     && x.Item != null
                     && x.Item.FifoRebuildFromDate != null)
            .Select(x => x.ItemId!)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (dirtyValuationItemIds.Count > 0)
        {
            await _fifoCostingService.FlushDirtyItemsAsync(dirtyValuationItemIds, cancellationToken);
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        if (asOfDate >= today)
        {
            return await _itemTransactionRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.TranType != null && x.TranType.ToLower() == "in"
                         && x.ItemId != null && x.ItemId != ""
                         && (x.VDate <= asOfDate || x.VType == "Op")
                         && x.RemainingQty > 0)
                .SumAsync(x => x.RemainingQty * x.Rate, cancellationToken);
        }

        var inBatches = await _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.TranType != null && x.TranType.ToLower() == "in"
                     && x.ItemId != null && x.ItemId != ""
                     && (x.VDate <= asOfDate || x.VType == "Op"))
            .Select(x => new { x.Id, x.QtyIn, x.Rate })
            .ToListAsync(cancellationToken);

        if (inBatches.Count == 0)
            return 0m;

        var consumptions = await _fifoMappingRepository.GetAll()
            .AsNoTracking()
            .Where(m => m.OutTransaction.VDate <= asOfDate)
            .GroupBy(m => m.InTransactionId)
            .Select(g => new { InTxId = g.Key, ConsumedQty = g.Sum(x => x.QtyConsumed) })
            .ToDictionaryAsync(x => x.InTxId, x => x.ConsumedQty, cancellationToken);

        decimal totalValue = 0m;
        foreach (var batch in inBatches)
        {
            var consumed = consumptions.GetValueOrDefault(batch.Id, 0m);
            var remaining = Math.Max(0m, batch.QtyIn - consumed);
            if (remaining > 0)
            {
                totalValue += remaining * batch.Rate;
            }
        }

        return Math.Round(totalValue, 2);
    }

    public async Task<ProfitByCustomerResponse> GetProfitByCustomerAsync(
        ProfitByCustomerFilter filter,
        CancellationToken cancellationToken)
    {
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var txQuery = _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate)
            .Where(x => !string.IsNullOrWhiteSpace(x.AccountId))
            .Where(x => (x.TranType == "out" && (x.VType == "SL" || x.VType == "SP"))
                     || (x.TranType == "in" && x.VType == "SR"));

        if (!string.IsNullOrWhiteSpace(filter.CustomerAccount))
        {
            txQuery = txQuery.Where(x => x.AccountId == filter.CustomerAccount);
        }

        var dirtyCustomerItemIds = await txQuery
            .Where(x => !string.IsNullOrWhiteSpace(x.ItemId) && x.Item != null && x.Item.FifoRebuildFromDate != null)
            .Select(x => x.ItemId!)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (dirtyCustomerItemIds.Count > 0)
        {
            await _fifoCostingService.FlushDirtyItemsAsync(dirtyCustomerItemIds, cancellationToken);
        }

        var rawTxs = await txQuery
            .Select(x => new
            {
                x.Id,
                x.AccountId,
                x.VDate,
                x.VNo,
                x.VType,
                x.TranType,
                x.ItemId,
                ItemTitle = x.Item != null ? x.Item.Title : x.ItemId,
                Unit = x.Item != null && x.Item.DefaultUnit != null ? x.Item.DefaultUnit.Title : (x.Unit != null ? x.Unit.Title : string.Empty),
                Qty = x.TranType == "out" ? x.QtyOut : x.QtyIn,
                x.Rate,
                Amount = x.Amount != 0 ? x.Amount : (x.TranType == "out" ? x.QtyOut * x.Rate : x.QtyIn * x.Rate),
                CostPrice = x.CostPrice ?? (x.Item != null ? x.Item.PriRate : 0m),
                CostAmount = x.CostAmount ?? ((x.TranType == "out" ? x.QtyOut : x.QtyIn) * (x.CostPrice ?? (x.Item != null ? x.Item.PriRate : 0m)))
            })
            .ToListAsync(cancellationToken);

        var accountIds = rawTxs.Select(x => x.AccountId!).Distinct().ToList();
        var accounts = await _chartOfAccountRepository.GetAll()
            .AsNoTracking()
            .Where(x => accountIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Title })
            .ToDictionaryAsync(x => x.Id, x => x.Title, cancellationToken);

        var customers = await _customerDetailRepository.GetAll()
            .AsNoTracking()
            .Where(x => accountIds.Contains(x.Id))
            .Select(x => new { AccountId = x.Id, City = x.Address, Phone = x.Phone1 })
            .ToDictionaryAsync(x => x.AccountId, x => x, cancellationToken);

        var customerGroups = rawTxs
            .GroupBy(x => x.AccountId!)
            .Select(g =>
            {
                var accountId = g.Key;
                var accountTitle = accounts.GetValueOrDefault(accountId, accountId);
                var custInfo = customers.GetValueOrDefault(accountId);

                var sales = g.Where(x => x.TranType == "out").ToList();
                var returns = g.Where(x => x.TranType == "in").ToList();

                var salesQty = sales.Sum(x => x.Qty);
                var returnQty = returns.Sum(x => x.Qty);
                var netQty = salesQty - returnQty;

                var salesAmt = sales.Sum(x => x.Amount);
                var returnAmt = returns.Sum(x => x.Amount);
                var netSales = salesAmt - returnAmt;

                var salesCost = sales.Sum(x => x.CostAmount);
                var returnCost = returns.Sum(x => x.CostAmount);
                var netCost = salesCost - returnCost;

                var invoiceCount = g.Select(x => x.VNo).Distinct().Count();

                var details = g
                    .OrderBy(x => x.VDate)
                    .ThenBy(x => x.VNo)
                    .Select(x => new ProfitByCustomerDetailLineResponse
                    {
                        VDate = x.VDate,
                        VNo = x.VNo,
                        VType = x.VType,
                        ItemId = x.ItemId ?? string.Empty,
                        ItemTitle = x.ItemTitle ?? string.Empty,
                        Unit = x.Unit,
                        Qty = x.TranType == "out" ? x.Qty : -x.Qty,
                        SaleRate = x.Rate,
                        SaleAmount = x.TranType == "out" ? x.Amount : -x.Amount,
                        CostPrice = x.CostPrice,
                        CostAmount = x.TranType == "out" ? x.CostAmount : -x.CostAmount
                    })
                    .ToList();

                return new ProfitByCustomerLineResponse
                {
                    AccountId = accountId,
                    AccountTitle = accountTitle,
                    City = custInfo?.City,
                    Phone = custInfo?.Phone,
                    InvoiceCount = invoiceCount,
                    TotalQty = netQty,
                    TotalSales = Math.Round(netSales, 2),
                    TotalCost = Math.Round(netCost, 2),
                    Details = details
                };
            })
            .OrderByDescending(x => x.GrossProfit)
            .ToList();

        return new ProfitByCustomerResponse
        {
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            TotalSales = Math.Round(customerGroups.Sum(x => x.TotalSales), 2),
            TotalCost = Math.Round(customerGroups.Sum(x => x.TotalCost), 2),
            TotalQtySold = customerGroups.Sum(x => x.TotalQty),
            Lines = customerGroups
        };
    }

    public async Task<byte[]> GetProfitByCustomerPdfAsync(
        ProfitByCustomerFilter filter,
        CancellationToken cancellationToken)
    {
        var response = await GetProfitByCustomerAsync(filter, cancellationToken);

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        string customerFilterText = string.Empty;
        if (!string.IsNullOrWhiteSpace(filter.CustomerAccount))
        {
            var acc = await _chartOfAccountRepository.GetAll()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == filter.CustomerAccount, cancellationToken);
            customerFilterText = acc != null ? $"{acc.Title} ({acc.Id})" : filter.CustomerAccount;
        }

        var header = new ProfitByCustomerReportHeader
        {
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            FromDate = response.FromDate,
            ToDate = response.ToDate,
            CustomerFilter = customerFilterText,
            GeneratedAt = DateTime.Now,
            TotalSales = response.TotalSales,
            TotalCost = response.TotalCost,
            TotalQtySold = response.TotalQtySold,
            TotalCustomers = response.CustomerCount
        };

        var items = response.Lines.Select(x => new ProfitByCustomerReportItem
        {
            AccountId = x.AccountId,
            AccountTitle = x.AccountTitle,
            City = x.City,
            InvoiceCount = x.InvoiceCount,
            TotalQty = x.TotalQty,
            TotalSales = x.TotalSales,
            TotalCost = x.TotalCost
        }).ToList();

        var document = new ProfitByCustomerDocument(header, items);
        return document.GeneratePdf();
    }

    public async Task<ProfitByItemResponse> GetProfitByItemAsync(
        ProfitByItemFilter filter,
        CancellationToken cancellationToken)
    {
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        var txQuery = _itemTransactionRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate)
            .Where(x => !string.IsNullOrWhiteSpace(x.ItemId))
            .Where(x => (x.TranType == "out" && (x.VType == "SL" || x.VType == "SP"))
                     || (x.TranType == "in" && x.VType == "SR"));

        if (!string.IsNullOrWhiteSpace(filter.ItemId))
        {
            txQuery = txQuery.Where(x => x.ItemId == filter.ItemId);
        }

        if (!string.IsNullOrWhiteSpace(filter.CategoryId))
        {
            txQuery = txQuery.Where(x => x.Item != null && x.Item.ItemCategoryId == filter.CategoryId);
        }

        var dirtyProfitItemIds = await txQuery
            .Where(x => x.Item != null && x.Item.FifoRebuildFromDate != null)
            .Select(x => x.ItemId!)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (dirtyProfitItemIds.Count > 0)
        {
            await _fifoCostingService.FlushDirtyItemsAsync(dirtyProfitItemIds, cancellationToken);
        }

        var rawTxs = await txQuery
            .Select(x => new
            {
                x.ItemId,
                ItemTitle = x.Item != null ? x.Item.Title : x.ItemId,
                Category = x.Item != null && x.Item.ItemCategory != null ? x.Item.ItemCategory.Title : string.Empty,
                RawPrimaryUnitId = x.Item != null ? x.Item.PrimaryUnitId : null,
                SecondaryUnitId = x.Item != null ? x.Item.SecondaryUnitId : null,
                DefaultUnitId = x.Item != null ? x.Item.DefaultUnitId : null,
                QtyInPack = x.Item != null ? x.Item.QtyInPack : null,
                PrimaryUnitTitle = x.Item != null && x.Item.PrimaryUnit != null ? (x.Item.PrimaryUnit.ShortTitle ?? x.Item.PrimaryUnit.Title) : null,
                DefaultUnitTitle = x.Item != null && x.Item.DefaultUnit != null ? (x.Item.DefaultUnit.ShortTitle ?? x.Item.DefaultUnit.Title) : null,
                SecondaryUnitTitle = x.Item != null && x.Item.SecondaryUnit != null ? (x.Item.SecondaryUnit.ShortTitle ?? x.Item.SecondaryUnit.Title) : null,
                x.TranType,
                Qty = x.TranType == "out" ? x.QtyOut : x.QtyIn,
                SecQty = x.TranType == "out" ? (x.SecQtyOut ?? 0m) : (x.SecQtyIn ?? 0m),
                x.Rate,
                Amount = x.Amount != 0 ? x.Amount : (x.TranType == "out" ? x.QtyOut * x.Rate : x.QtyIn * x.Rate),
                CostPrice = x.CostPrice ?? (x.Item != null ? x.Item.PriRate : 0m),
                CostAmount = x.CostAmount ?? ((x.TranType == "out" ? x.QtyOut : x.QtyIn) * (x.CostPrice ?? (x.Item != null ? x.Item.PriRate : 0m)))
            })
            .ToListAsync(cancellationToken);

        var isWanda = _currentTenant.HasVariablePackFeature;

        var itemGroups = rawTxs
            .GroupBy(x => new
            {
                x.ItemId,
                x.ItemTitle,
                x.Category,
                x.RawPrimaryUnitId,
                x.SecondaryUnitId,
                x.DefaultUnitId,
                x.QtyInPack,
                x.PrimaryUnitTitle,
                x.DefaultUnitTitle,
                x.SecondaryUnitTitle
            })
            .Select(g =>
            {
                var packFactor = g.Key.QtyInPack > 0 ? g.Key.QtyInPack.Value : 1m;
                var effectiveDefaultUnitId = !string.IsNullOrWhiteSpace(g.Key.DefaultUnitId)
                    ? g.Key.DefaultUnitId
                    : (!string.IsNullOrWhiteSpace(g.Key.SecondaryUnitId) ? g.Key.SecondaryUnitId : g.Key.RawPrimaryUnitId);
                var isSecDefault = !string.IsNullOrWhiteSpace(g.Key.SecondaryUnitId)
                    && string.Equals(effectiveDefaultUnitId, g.Key.SecondaryUnitId, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(g.Key.SecondaryUnitId, g.Key.RawPrimaryUnitId, StringComparison.OrdinalIgnoreCase);
                var defaultUnitTitle = isSecDefault
                    ? (g.Key.DefaultUnitTitle ?? g.Key.SecondaryUnitTitle ?? effectiveDefaultUnitId ?? string.Empty)
                    : (g.Key.DefaultUnitTitle ?? g.Key.PrimaryUnitTitle ?? effectiveDefaultUnitId ?? string.Empty);

                var sales = g.Where(x => x.TranType == "out").ToList();
                var returns = g.Where(x => x.TranType == "in").ToList();

                decimal ComputeDefaultUnitQty(decimal pri, decimal sec)
                {
                    if (isWanda)
                    {
                        return isSecDefault
                            ? (sec != 0m ? sec : (packFactor > 0 ? pri / packFactor : pri))
                            : pri;
                    }
                    else
                    {
                        return isSecDefault
                            ? (sec + (packFactor > 0 ? pri / packFactor : pri))
                            : (pri + (sec * (packFactor > 1 ? packFactor : 1m)));
                    }
                }

                var salesQty = sales.Sum(x => ComputeDefaultUnitQty(x.Qty, x.SecQty));
                var returnQty = returns.Sum(x => ComputeDefaultUnitQty(x.Qty, x.SecQty));
                var netQty = salesQty - returnQty;

                var salesAmt = sales.Sum(x => x.Amount);
                var returnAmt = returns.Sum(x => x.Amount);
                var netSales = salesAmt - returnAmt;

                var salesCost = sales.Sum(x => x.CostAmount);
                var returnCost = returns.Sum(x => x.CostAmount);
                var netCost = salesCost - returnCost;

                return new ProfitByItemLineResponse
                {
                    ItemId = g.Key.ItemId!,
                    ItemTitle = g.Key.ItemTitle ?? g.Key.ItemId!,
                    Category = g.Key.Category,
                    Unit = defaultUnitTitle,
                    TotalQty = netQty,
                    TotalSales = Math.Round(netSales, 2),
                    TotalCost = Math.Round(netCost, 2)
                };
            })
            .OrderByDescending(x => x.GrossProfit)
            .ToList();

        return new ProfitByItemResponse
        {
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            TotalSales = Math.Round(itemGroups.Sum(x => x.TotalSales), 2),
            TotalCost = Math.Round(itemGroups.Sum(x => x.TotalCost), 2),
            TotalQtySold = itemGroups.Sum(x => x.TotalQty),
            Lines = itemGroups
        };
    }

    public async Task<byte[]> GetProfitByItemPdfAsync(
        ProfitByItemFilter filter,
        CancellationToken cancellationToken)
    {
        var response = await GetProfitByItemAsync(filter, cancellationToken);

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        var header = new ProfitByItemReportHeader
        {
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            FromDate = response.FromDate,
            ToDate = response.ToDate,
            ItemFilter = filter.ItemId,
            CategoryFilter = filter.CategoryId,
            GeneratedAt = DateTime.Now,
            TotalSales = response.TotalSales,
            TotalCost = response.TotalCost,
            TotalQtySold = response.TotalQtySold,
            TotalItems = response.ItemCount
        };

        var items = response.Lines.Select(x => new ProfitByItemReportItem
        {
            ItemId = x.ItemId,
            ItemTitle = x.ItemTitle,
            Category = x.Category,
            Unit = x.Unit,
            TotalQty = x.TotalQty,
            TotalSales = x.TotalSales,
            TotalCost = x.TotalCost
        }).ToList();

        var document = new ProfitByItemDocument(header, items);
        return document.GeneratePdf();
    }

    public async Task<byte[]> GetBarcodeLabelsPdfAsync(
        BarcodePrintRequest request,
        CancellationToken cancellationToken)
    {
        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        string companyName = company?.CompanyName ?? "Retail Suite";

        var document = new BarcodeDocument(request, companyName);
        return document.GeneratePdf();
    }
}

