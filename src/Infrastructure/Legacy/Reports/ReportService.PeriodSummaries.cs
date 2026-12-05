using System.Globalization;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using Retailer.Application.Common.Exceptions;
using Retailer.Application.Legacy.Reports;
using Retailer.Infrastructure.Reporting.QuestPdf.Documents;
using Retailer.Infrastructure.Reporting.QuestPdf.Models;

namespace Retailer.Infrastructure.Legacy.Reports;

internal partial class ReportService
{
    private static string NormalizeGroupBy(string? groupBy) =>
        string.Equals(groupBy?.Trim(), "month", StringComparison.OrdinalIgnoreCase) ? "month" : "day";

    private static (string Key, string Label, DateOnly PeriodDate) GetPeriodBucket(DateOnly date, bool isMonth)
    {
        if (isMonth)
        {
            var firstOfMonth = new DateOnly(date.Year, date.Month, 1);
            return (
                firstOfMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                firstOfMonth.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                firstOfMonth
            );
        }

        return (
            date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            date.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture),
            date
        );
    }

    public async Task<SaleSummaryResponse> GetSaleSummaryAsync(
        SaleSummaryFilter filter,
        CancellationToken cancellationToken)
    {
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        string groupBy = NormalizeGroupBy(filter.GroupBy);
        bool isMonth = groupBy == "month";

        // 1. Standard / Wanda Sales (SaleMaster + Sale details)
        var saleMastersQuery = _saleMasterRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate);

        if (!string.IsNullOrWhiteSpace(filter.CustomerAccount))
        {
            saleMastersQuery = saleMastersQuery.Where(x => x.AccountId == filter.CustomerAccount);
        }

        var saleMasters = await saleMastersQuery
            .Select(x => new
            {
                x.Id,
                x.VDate,
                x.VNo,
                Amount = x.Amount ?? x.NetAmount ?? 0m,
                Discount = x.Discount ?? 0m,
                NetAmount = x.NetAmount ?? ((x.Amount ?? 0m) - (x.Discount ?? 0m)),
                CashReceived = x.CashReceipt - (x.CashBack ?? 0m)
            })
            .ToListAsync(cancellationToken);

        var saleMasterIds = saleMasters.Select(x => x.Id).ToList();
        var saleQtyByMaster = saleMasterIds.Count > 0
            ? await _saleRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.SaleMasterId.HasValue && saleMasterIds.Contains(x.SaleMasterId.Value))
                .GroupBy(x => x.SaleMasterId!.Value)
                .Select(g => new { MasterId = g.Key, Qty = g.Sum(d => d.Qty) })
                .ToDictionaryAsync(x => x.MasterId, x => x.Qty, cancellationToken)
            : new Dictionary<int, decimal>();

        // 2. Sale Supplies (SaleSupplyDetail joined with SaleSupplyMaster)
        var supplyDetailsQuery = _saleSupplyDetailRepository.GetAll()
            .AsNoTracking()
            .Where(d => d.SaleSupplyMaster != null
                     && d.SaleSupplyMaster.VDate >= filter.FromDate
                     && d.SaleSupplyMaster.VDate <= filter.ToDate);

        if (!string.IsNullOrWhiteSpace(filter.CustomerAccount))
        {
            supplyDetailsQuery = supplyDetailsQuery.Where(d => d.CustomerAccountId == filter.CustomerAccount);
        }

        var supplyDetails = await supplyDetailsQuery
            .Select(d => new
            {
                VDate = d.SaleSupplyMaster!.VDate,
                d.VNo,
                d.Qty,
                d.Discount,
                d.Amount
            })
            .ToListAsync(cancellationToken);

        // 3. Sale Returns (SaleRetMaster + SaleRetDetail)
        var saleRetMastersQuery = _saleRetMasterRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate);

        if (!string.IsNullOrWhiteSpace(filter.CustomerAccount))
        {
            saleRetMastersQuery = saleRetMastersQuery.Where(x => x.AccountId == filter.CustomerAccount);
        }

        var saleRetMasters = await saleRetMastersQuery
            .Select(x => new
            {
                x.Id,
                x.VDate,
                ReturnAmount = x.NetAmount ?? x.Amount ?? 0m,
                CashRefund = x.CashReceipt - (x.CashBack ?? 0m)
            })
            .ToListAsync(cancellationToken);

        var saleRetMasterIds = saleRetMasters.Select(x => x.Id).ToList();
        var saleRetQtyByMaster = saleRetMasterIds.Count > 0
            ? await _saleRetDetailRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.SaleRetMasterId.HasValue && saleRetMasterIds.Contains(x.SaleRetMasterId.Value))
                .GroupBy(x => x.SaleRetMasterId!.Value)
                .Select(g => new { MasterId = g.Key, Qty = g.Sum(d => d.Qty) })
                .ToDictionaryAsync(x => x.MasterId, x => x.Qty, cancellationToken)
            : new Dictionary<int, decimal>();

        // Aggregate into period buckets
        var buckets = new Dictionary<string, SaleSummaryLineResponse>();
        var supplyVouchersPerBucket = new Dictionary<string, HashSet<string>>();

        SaleSummaryLineResponse GetOrAddBucket(DateOnly date)
        {
            var (key, label, periodDate) = GetPeriodBucket(date, isMonth);
            if (!buckets.TryGetValue(key, out var line))
            {
                line = new SaleSummaryLineResponse
                {
                    PeriodKey = key,
                    PeriodLabel = label,
                    PeriodDate = periodDate
                };
                buckets[key] = line;
            }
            return line;
        }

        foreach (var m in saleMasters)
        {
            var line = GetOrAddBucket(m.VDate);
            line.InvoiceCount += 1;
            line.SalesQty += saleQtyByMaster.GetValueOrDefault(m.Id, 0m);
            line.GrossSales += m.Amount;
            line.Discount += m.Discount;
            line.NetSales += m.NetAmount;
            line.CashReceived += m.CashReceived;
        }

        foreach (var d in supplyDetails)
        {
            var line = GetOrAddBucket(d.VDate);
            if (!supplyVouchersPerBucket.TryGetValue(line.PeriodKey, out var vnos))
            {
                vnos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                supplyVouchersPerBucket[line.PeriodKey] = vnos;
            }
            if (!string.IsNullOrWhiteSpace(d.VNo) && vnos.Add(d.VNo))
            {
                line.InvoiceCount += 1;
            }
            line.SalesQty += d.Qty;
            line.GrossSales += d.Amount + d.Discount;
            line.Discount += d.Discount;
            line.NetSales += d.Amount;
        }

        foreach (var r in saleRetMasters)
        {
            var line = GetOrAddBucket(r.VDate);
            line.ReturnCount += 1;
            line.ReturnQty += saleRetQtyByMaster.GetValueOrDefault(r.Id, 0m);
            line.ReturnAmount += r.ReturnAmount;
            line.NetSales -= r.ReturnAmount;
            line.CashReceived -= r.CashRefund;
        }

        var lines = buckets.Values
            .OrderBy(x => x.PeriodDate)
            .Select(x =>
            {
                x.GrossSales = Math.Round(x.GrossSales, 2);
                x.Discount = Math.Round(x.Discount, 2);
                x.ReturnAmount = Math.Round(x.ReturnAmount, 2);
                x.NetSales = Math.Round(x.NetSales, 2);
                x.CashReceived = Math.Round(x.CashReceived, 2);
                return x;
            })
            .ToList();

        return new SaleSummaryResponse
        {
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            GroupBy = groupBy,
            TotalInvoices = lines.Sum(x => x.InvoiceCount),
            TotalReturnInvoices = lines.Sum(x => x.ReturnCount),
            TotalQty = lines.Sum(x => x.SalesQty),
            TotalReturnQty = lines.Sum(x => x.ReturnQty),
            TotalGrossSales = Math.Round(lines.Sum(x => x.GrossSales), 2),
            TotalDiscount = Math.Round(lines.Sum(x => x.Discount), 2),
            TotalReturnAmount = Math.Round(lines.Sum(x => x.ReturnAmount), 2),
            TotalNetSales = Math.Round(lines.Sum(x => x.NetSales), 2),
            TotalCashReceived = Math.Round(lines.Sum(x => x.CashReceived), 2),
            Lines = lines
        };
    }

    public async Task<byte[]> GetSaleSummaryPdfAsync(
        SaleSummaryFilter filter,
        CancellationToken cancellationToken)
    {
        var response = await GetSaleSummaryAsync(filter, cancellationToken);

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

        var header = new SaleSummaryReportHeader
        {
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            FromDate = response.FromDate,
            ToDate = response.ToDate,
            GroupBy = response.GroupBy,
            CustomerFilter = customerFilterText,
            GeneratedAt = DateTime.Now,
            TotalInvoices = response.TotalInvoices,
            TotalReturnInvoices = response.TotalReturnInvoices,
            TotalQty = response.TotalQty,
            TotalReturnQty = response.TotalReturnQty,
            TotalGrossSales = response.TotalGrossSales,
            TotalDiscount = response.TotalDiscount,
            TotalReturnAmount = response.TotalReturnAmount,
            TotalNetSales = response.TotalNetSales,
            TotalCashReceived = response.TotalCashReceived,
            PeriodCount = response.PeriodCount
        };

        var items = response.Lines.Select(x => new SaleSummaryReportItem
        {
            PeriodKey = x.PeriodKey,
            PeriodLabel = x.PeriodLabel,
            PeriodDate = x.PeriodDate,
            InvoiceCount = x.InvoiceCount,
            ReturnCount = x.ReturnCount,
            SalesQty = x.SalesQty,
            ReturnQty = x.ReturnQty,
            GrossSales = x.GrossSales,
            Discount = x.Discount,
            ReturnAmount = x.ReturnAmount,
            NetSales = x.NetSales,
            CashReceived = x.CashReceived
        }).ToList();

        var doc = new SaleSummaryDocument(header, items);
        return doc.GeneratePdf();
    }

    public async Task<PurchaseSummaryResponse> GetPurchaseSummaryAsync(
        PurchaseSummaryFilter filter,
        CancellationToken cancellationToken)
    {
        if (filter.ToDate < filter.FromDate)
            throw new BadRequestException("To date must be greater than or equal to from date.");

        string groupBy = NormalizeGroupBy(filter.GroupBy);
        bool isMonth = groupBy == "month";

        // 1. Purchases (PurchaseMaster + PurchaseDetail)
        var purchaseMastersQuery = _purchaseMasterRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate);

        if (!string.IsNullOrWhiteSpace(filter.VendorAccount))
        {
            purchaseMastersQuery = purchaseMastersQuery.Where(x => x.AccountId == filter.VendorAccount);
        }

        var purchaseMasters = await purchaseMastersQuery
            .Select(x => new
            {
                x.Id,
                x.VDate,
                Amount = x.Amount ?? 0m,
                CashPaid = x.CashPaid - (x.CashBack ?? 0m)
            })
            .ToListAsync(cancellationToken);

        var purchaseMasterIds = purchaseMasters.Select(x => x.Id).ToList();
        var purchaseDetailsAgg = purchaseMasterIds.Count > 0
            ? await _purchaseDetailRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.PurchaseMasterId.HasValue && purchaseMasterIds.Contains(x.PurchaseMasterId.Value))
                .GroupBy(x => x.PurchaseMasterId!.Value)
                .Select(g => new
                {
                    MasterId = g.Key,
                    Qty = g.Sum(d => d.Qty),
                    Discount = g.Sum(d => d.AddLess < 0m ? -d.AddLess : 0m)
                })
                .ToDictionaryAsync(x => x.MasterId, x => (x.Qty, x.Discount), cancellationToken)
            : new Dictionary<int, (decimal Qty, decimal Discount)>();

        // 2. Purchase Returns (PurchaseRetMaster + PurchaseRetDetail)
        var purchaseRetMastersQuery = _purchaseRetMasterRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VDate >= filter.FromDate && x.VDate <= filter.ToDate);

        if (!string.IsNullOrWhiteSpace(filter.VendorAccount))
        {
            purchaseRetMastersQuery = purchaseRetMastersQuery.Where(x => x.AccountId == filter.VendorAccount);
        }

        var purchaseRetMasters = await purchaseRetMastersQuery
            .Select(x => new
            {
                x.Id,
                x.VDate,
                ReturnAmount = x.Amount ?? 0m
            })
            .ToListAsync(cancellationToken);

        var purchaseRetMasterIds = purchaseRetMasters.Select(x => x.Id).ToList();
        var purchaseRetQtyByMaster = purchaseRetMasterIds.Count > 0
            ? await _purchaseRetDetailRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.PurchaseRetMasterId.HasValue && purchaseRetMasterIds.Contains(x.PurchaseRetMasterId.Value))
                .GroupBy(x => x.PurchaseRetMasterId!.Value)
                .Select(g => new { MasterId = g.Key, Qty = g.Sum(d => d.Qty) })
                .ToDictionaryAsync(x => x.MasterId, x => x.Qty, cancellationToken)
            : new Dictionary<int, decimal>();

        var buckets = new Dictionary<string, PurchaseSummaryLineResponse>();

        PurchaseSummaryLineResponse GetOrAddBucket(DateOnly date)
        {
            var (key, label, periodDate) = GetPeriodBucket(date, isMonth);
            if (!buckets.TryGetValue(key, out var line))
            {
                line = new PurchaseSummaryLineResponse
                {
                    PeriodKey = key,
                    PeriodLabel = label,
                    PeriodDate = periodDate
                };
                buckets[key] = line;
            }
            return line;
        }

        foreach (var m in purchaseMasters)
        {
            var line = GetOrAddBucket(m.VDate);
            decimal qty = 0m;
            decimal discount = 0m;
            if (purchaseDetailsAgg.TryGetValue(m.Id, out var agg))
            {
                qty = (decimal)agg.Qty;
                discount = (decimal)agg.Discount;
            }

            line.InvoiceCount += 1;
            line.PurchaseQty += qty;
            line.GrossPurchases += m.Amount + discount;
            line.Discount += discount;
            line.NetPurchases += m.Amount;
            line.CashPaid += m.CashPaid;
        }

        foreach (var r in purchaseRetMasters)
        {
            var line = GetOrAddBucket(r.VDate);
            line.ReturnCount += 1;
            line.ReturnQty += purchaseRetQtyByMaster.GetValueOrDefault(r.Id, 0m);
            line.ReturnAmount += r.ReturnAmount;
            line.NetPurchases -= r.ReturnAmount;
        }

        var lines = buckets.Values
            .OrderBy(x => x.PeriodDate)
            .Select(x =>
            {
                x.GrossPurchases = Math.Round(x.GrossPurchases, 2);
                x.Discount = Math.Round(x.Discount, 2);
                x.ReturnAmount = Math.Round(x.ReturnAmount, 2);
                x.NetPurchases = Math.Round(x.NetPurchases, 2);
                x.CashPaid = Math.Round(x.CashPaid, 2);
                return x;
            })
            .ToList();

        return new PurchaseSummaryResponse
        {
            FromDate = filter.FromDate,
            ToDate = filter.ToDate,
            GroupBy = groupBy,
            TotalInvoices = lines.Sum(x => x.InvoiceCount),
            TotalReturnInvoices = lines.Sum(x => x.ReturnCount),
            TotalQty = lines.Sum(x => x.PurchaseQty),
            TotalReturnQty = lines.Sum(x => x.ReturnQty),
            TotalGrossPurchases = Math.Round(lines.Sum(x => x.GrossPurchases), 2),
            TotalDiscount = Math.Round(lines.Sum(x => x.Discount), 2),
            TotalReturnAmount = Math.Round(lines.Sum(x => x.ReturnAmount), 2),
            TotalNetPurchases = Math.Round(lines.Sum(x => x.NetPurchases), 2),
            TotalCashPaid = Math.Round(lines.Sum(x => x.CashPaid), 2),
            Lines = lines
        };
    }

    public async Task<byte[]> GetPurchaseSummaryPdfAsync(
        PurchaseSummaryFilter filter,
        CancellationToken cancellationToken)
    {
        var response = await GetPurchaseSummaryAsync(filter, cancellationToken);

        var company = await _companyDetailRepository.GetAll()
            .AsNoTracking()
            .FirstOrDefaultAsync(cancellationToken);

        string vendorFilterText = string.Empty;
        if (!string.IsNullOrWhiteSpace(filter.VendorAccount))
        {
            var acc = await _chartOfAccountRepository.GetAll()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == filter.VendorAccount, cancellationToken);
            vendorFilterText = acc != null ? $"{acc.Title} ({acc.Id})" : filter.VendorAccount;
        }

        var header = new PurchaseSummaryReportHeader
        {
            CompanyName = company?.CompanyName ?? "Retail Suite Enterprise",
            FromDate = response.FromDate,
            ToDate = response.ToDate,
            GroupBy = response.GroupBy,
            VendorFilter = vendorFilterText,
            GeneratedAt = DateTime.Now,
            TotalInvoices = response.TotalInvoices,
            TotalReturnInvoices = response.TotalReturnInvoices,
            TotalQty = response.TotalQty,
            TotalReturnQty = response.TotalReturnQty,
            TotalGrossPurchases = response.TotalGrossPurchases,
            TotalDiscount = response.TotalDiscount,
            TotalReturnAmount = response.TotalReturnAmount,
            TotalNetPurchases = response.TotalNetPurchases,
            TotalCashPaid = response.TotalCashPaid,
            PeriodCount = response.PeriodCount
        };

        var items = response.Lines.Select(x => new PurchaseSummaryReportItem
        {
            PeriodKey = x.PeriodKey,
            PeriodLabel = x.PeriodLabel,
            PeriodDate = x.PeriodDate,
            InvoiceCount = x.InvoiceCount,
            ReturnCount = x.ReturnCount,
            PurchaseQty = x.PurchaseQty,
            ReturnQty = x.ReturnQty,
            GrossPurchases = x.GrossPurchases,
            Discount = x.Discount,
            ReturnAmount = x.ReturnAmount,
            NetPurchases = x.NetPurchases,
            CashPaid = x.CashPaid
        }).ToList();

        var doc = new PurchaseSummaryDocument(header, items);
        return doc.GeneratePdf();
    }
}
