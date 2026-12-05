using Microsoft.EntityFrameworkCore;
using Retailer.Application.Common.Exceptions;
using Retailer.Application.Common.Interfaces;
using Retailer.Application.Common.Models;
using Retailer.Application.Common.Persistence;
using Retailer.Application.Legacy.Common;
using Retailer.Application.Legacy.Receipts;
using Retailer.Application.Legacy.SaleOrders;
using Retailer.Application.Legacy.Sales;
using Retailer.Domain.Common.Enums;
using Retailer.Domain.Legacy;
using Retailer.Shared.Common.Constants;
using Retailer.Shared.Common;

namespace Retailer.Infrastructure.Legacy.SaleOrders;

internal class SaleOrderService : ISaleOrderService
{
    private const string VType = "SO";

    private readonly IRepository<SaleOrderMaster> _masterRepo;
    private readonly IRepository<SaleOrderDetail> _detailRepo;
    private readonly IRepository<ChartOfAccount> _accountRepo;
    private readonly IRepository<ItemDetail> _itemRepo;
    private readonly IRepository<Unit> _unitRepo;
    private readonly IRepository<Narration> _narrationRepo;
    private readonly IRepository<SaleMaster> _saleMasterRepo;
    private readonly IRepository<JobOrder> _jobOrderRepo;
    private readonly ISaleService _saleService;
    private readonly IReceiptService _receiptService;
    private readonly IOrderFulfillmentSyncService _syncService;
    private readonly ICurrentUser _currentUser;

    public SaleOrderService(
        IRepository<SaleOrderMaster> masterRepo,
        IRepository<SaleOrderDetail> detailRepo,
        IRepository<ChartOfAccount> accountRepo,
        IRepository<ItemDetail> itemRepo,
        IRepository<Unit> unitRepo,
        IRepository<Narration> narrationRepo,
        IRepository<SaleMaster> saleMasterRepo,
        IRepository<JobOrder> jobOrderRepo,
        ISaleService saleService,
        IReceiptService receiptService,
        IOrderFulfillmentSyncService syncService,
        ICurrentUser currentUser)
    {
        _masterRepo = masterRepo;
        _detailRepo = detailRepo;
        _accountRepo = accountRepo;
        _itemRepo = itemRepo;
        _unitRepo = unitRepo;
        _narrationRepo = narrationRepo;
        _saleMasterRepo = saleMasterRepo;
        _jobOrderRepo = jobOrderRepo;
        _saleService = saleService;
        _receiptService = receiptService;
        _syncService = syncService;
        _currentUser = currentUser;
    }

    public async Task<PaginationResponse<SaleOrderListItemResponse>> GetPagedListAsync(
        SaleOrderPagedListFilter filter,
        CancellationToken cancellationToken)
    {
        var query = _masterRepo.GetAll()
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.Details)
            .Where(x => x.VType == VType);

        if (filter.FromDate.HasValue)
            query = query.Where(x => x.VDate >= filter.FromDate.Value);
        if (filter.ToDate.HasValue)
            query = query.Where(x => x.VDate <= filter.ToDate.Value);
        if (!string.IsNullOrWhiteSpace(filter.AccountId))
            query = query.Where(x => x.AccountId == filter.AccountId);
        if (!string.IsNullOrWhiteSpace(filter.VoucherNo))
            query = query.Where(x => x.VNo.Contains(filter.VoucherNo));
        if (filter.Status.HasValue)
            query = query.Where(x => x.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(x =>
                x.VNo.ToLower().Contains(term) ||
                (x.ReferenceNo != null && x.ReferenceNo.ToLower().Contains(term)) ||
                (x.Account != null && x.Account.Title.ToLower().Contains(term)));
        }

        int totalCount = await query.CountAsync(cancellationToken);
        int page = filter.PageNumber > 0 ? filter.PageNumber : 1;
        int pageSize = filter.PageSize > 0 ? filter.PageSize : 20;

        var masters = await query
            .OrderByDescending(x => x.VDate)
            .ThenByDescending(x => x.VNo)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var vNos = masters.Select(x => x.VNo).ToList();
        var jobOrderLinks = await _jobOrderRepo.GetAll()
            .AsNoTracking()
            .Where(j => j.SaleOrderVNo != null && vNos.Contains(j.SaleOrderVNo) && j.Status != JobOrderStatus.Cancelled)
            .Select(j => new { j.SaleOrderVNo, j.VNo })
            .ToListAsync(cancellationToken);

        var joBySo = jobOrderLinks
            .GroupBy(x => x.SaleOrderVNo!)
            .ToDictionary(g => g.Key, g => g.First().VNo);

        var data = masters.Select(m =>
        {
            decimal totalQty = m.Details.Sum(d => d.Qty);
            decimal fulfilledQty = m.Details.Sum(d => d.FulfilledQty);
            int pct = totalQty > 0 ? (int)Math.Min(100, Math.Round((fulfilledQty / totalQty) * 100m)) : 0;

            return new SaleOrderListItemResponse
            {
                Id = m.Id,
                Date = m.VDate,
                VoucherNo = m.VNo,
                AccountId = m.AccountId,
                AccountTitle = m.Account?.Title ?? m.AccountId,
                ExpectedDeliveryDate = m.ExpectedDeliveryDate,
                ReferenceNo = m.ReferenceNo,
                Amount = m.Amount,
                Discount = m.Discount,
                NetAmount = m.NetAmount,
                AdvanceAmount = m.AdvanceAmount,
                AdvanceVoucherNo = m.AdvanceVoucherNo,
                Status = m.Status,
                TotalQty = totalQty,
                FulfilledQty = fulfilledQty,
                FulfillmentPercent = pct,
                LinkedJobOrderVNo = joBySo.GetValueOrDefault(m.VNo),
                ApprovedBy = m.ApprovedBy,
                ApprovedOn = m.ApprovedOn,
                CreatedBy = m.CreatedBy,
                CreatedOn = m.CreatedOn
            };
        }).ToList();

        return new PaginationResponse<SaleOrderListItemResponse>(data, totalCount, page, pageSize);
    }

    public async Task<SaleOrderDetailResponse> GetDetailAsync(string voucherNo, CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.Narration)
            .Include(x => x.Details)
                .ThenInclude(d => d.Item)
            .Include(x => x.Details)
                .ThenInclude(d => d.Unit)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Sale Order {voucherNo} not found.");

        var linkedSales = await _saleMasterRepo.GetAll()
            .AsNoTracking()
            .Include(s => s.Account)
            .Where(s => s.VType == "SL" && s.SaleOrderVNo == voucherNo)
            .OrderByDescending(s => s.VDate)
            .ThenByDescending(s => s.VNo)
            .Select(s => new LinkedVoucherSummary
            {
                VType = s.VType,
                VNo = s.VNo,
                Date = s.VDate,
                AccountTitle = s.Account != null ? s.Account.Title : s.AccountId,
                Amount = s.NetAmount ?? s.Amount ?? 0
            })
            .ToListAsync(cancellationToken);

        var linkedJo = await _jobOrderRepo.GetAll()
            .AsNoTracking()
            .Where(j => j.SaleOrderVNo == voucherNo && j.Status != JobOrderStatus.Cancelled)
            .Select(j => j.VNo)
            .FirstOrDefaultAsync(cancellationToken);

        decimal totalQty = master.Details.Sum(d => d.Qty);
        decimal fulfilledQty = master.Details.Sum(d => d.FulfilledQty);
        int pct = totalQty > 0 ? (int)Math.Min(100, Math.Round((fulfilledQty / totalQty) * 100m)) : 0;

        return new SaleOrderDetailResponse
        {
            Id = master.Id,
            Date = master.VDate,
            VoucherNo = master.VNo,
            AccountId = master.AccountId,
            AccountTitle = master.Account?.Title ?? master.AccountId,
            ExpectedDeliveryDate = master.ExpectedDeliveryDate,
            ReferenceNo = master.ReferenceNo,
            Descr = master.Descr,
            NarrationId = master.NarrationId,
            NarrationTitle = master.Narration?.Title,
            Amount = master.Amount,
            Discount = master.Discount,
            NetAmount = master.NetAmount,
            AdvanceAmount = master.AdvanceAmount,
            AdvanceVoucherNo = master.AdvanceVoucherNo,
            Status = master.Status,
            TotalQty = totalQty,
            FulfilledQty = fulfilledQty,
            FulfillmentPercent = pct,
            LinkedJobOrderVNo = linkedJo,
            ApprovedBy = master.ApprovedBy,
            ApprovedOn = master.ApprovedOn,
            Remarks = master.Remarks,
            CreatedBy = master.CreatedBy,
            CreatedOn = master.CreatedOn,
            Lines = master.Details.OrderBy(d => d.Seq).Select(d => new SaleOrderLineResponse
            {
                Id = d.Id,
                Seq = d.Seq,
                ItemId = d.ItemId,
                ItemName = d.Item?.Title ?? d.ItemId,
                ItemCode = d.Item?.ItemKey ?? d.Item?.Barcode,
                UnitId = d.UnitId,
                UnitTitle = d.Unit?.Title,
                QtyInPack = d.QtyInPack,
                Packing = d.Packing,
                Qty = d.Qty,
                FulfilledQty = d.FulfilledQty,
                GrossRate = d.GrossRate,
                Discount = d.Discount,
                Carriage = d.Carriage,
                Amount = d.Amount,
                SecUnitId = d.SecUnitId,
                SecQty = d.SecQty,
                SecRate = d.SecRate,
                Remarks = d.Remarks
            }).ToList(),
            LinkedSales = linkedSales
        };
    }

    public async Task<string> CreateAsync(SaleOrderCreateRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.AccountId))
            throw new ConflictException("Customer account is required.");
        if (request.Lines is null || request.Lines.Count == 0)
            throw new ConflictException("At least one line item is required.");

        string voucherNo = await GenerateNextVoucherNoAsync(cancellationToken);

        var (grossAmount, lineDiscounts, details) = BuildDetails(voucherNo, request.Lines);
        decimal totalDiscount = lineDiscounts + request.Discount;
        decimal netAmount = grossAmount - totalDiscount;

        var master = new SaleOrderMaster
        {
            VDate = request.Date,
            VTime = PakistanTime.CurrentTime,
            VType = VType,
            VNo = voucherNo,
            AccountId = request.AccountId,
            ExpectedDeliveryDate = request.ExpectedDeliveryDate,
            ReferenceNo = request.ReferenceNo,
            Descr = request.Descr,
            NarrationId = request.NarrationId,
            Amount = grossAmount,
            Discount = request.Discount,
            NetAmount = netAmount,
            Status = OrderStatus.Draft,
            Remarks = request.Remarks,
            Details = details
        };

        await _masterRepo.AddAsync(master, true);
        return voucherNo;
    }

    public async Task UpdateAsync(string voucherNo, SaleOrderUpdateRequest request, CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Sale Order {voucherNo} not found.");

        if (master.Status != OrderStatus.Draft && master.Status != OrderStatus.Approved)
            throw new ConflictException($"Cannot edit Sale Order {voucherNo} in status {master.Status}.");
        if (master.Details.Any(d => d.FulfilledQty > 0))
            throw new ConflictException("Cannot edit a Sale Order that already has fulfilled deliveries.");

        if (request.Lines is null || request.Lines.Count == 0)
            throw new ConflictException("At least one line item is required.");

        await _detailRepo.DeleteRangeAsync(master.Details.ToList(), false);

        var (grossAmount, lineDiscounts, newDetails) = BuildDetails(voucherNo, request.Lines);
        foreach (var d in newDetails)
        {
            d.SaleOrderMasterId = master.Id;
        }

        master.VDate = request.Date;
        master.AccountId = request.AccountId;
        master.ExpectedDeliveryDate = request.ExpectedDeliveryDate;
        master.ReferenceNo = request.ReferenceNo;
        master.Descr = request.Descr;
        master.NarrationId = request.NarrationId;
        master.Amount = grossAmount;
        master.Discount = request.Discount;
        master.NetAmount = grossAmount - (lineDiscounts + request.Discount);
        master.Remarks = request.Remarks;
        master.Details = newDetails;

        await _masterRepo.UpdateAsync(master, true);
    }

    public async Task DeleteAsync(string voucherNo, CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Sale Order {voucherNo} not found.");

        if (master.Details.Any(d => d.FulfilledQty > 0))
            throw new ConflictException("Cannot delete a Sale Order with fulfilled sales. Delete the linked sales first.");

        var hasLinkedJo = await _jobOrderRepo.GetAll()
            .AnyAsync(j => j.SaleOrderVNo == voucherNo && j.Status != JobOrderStatus.Cancelled, cancellationToken);
        if (hasLinkedJo)
            throw new ConflictException("Cannot delete a Sale Order linked to an active Job Order.");

        await _detailRepo.DeleteRangeAsync(master.Details.ToList(), false);
        await _masterRepo.DeleteAsync(master, true);
    }

    public async Task ApproveAsync(string voucherNo, CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Sale Order {voucherNo} not found.");

        if (master.Status != OrderStatus.Draft)
            throw new ConflictException($"Only Draft Sale Orders can be approved. Current status: {master.Status}.");

        master.Status = OrderStatus.Approved;
        master.ApprovedBy = GetActorName();
        master.ApprovedOn = PakistanTime.Now;
        await _masterRepo.UpdateAsync(master, true);
    }

    public async Task CancelAsync(string voucherNo, string? reason, CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Sale Order {voucherNo} not found.");

        if (master.Details.Any(d => d.FulfilledQty > 0))
            throw new ConflictException("Cannot cancel a Sale Order with existing deliveries. Use Close instead.");

        master.Status = OrderStatus.Cancelled;
        if (!string.IsNullOrWhiteSpace(reason))
            master.Remarks = string.IsNullOrWhiteSpace(master.Remarks) ? $"Cancelled: {reason}" : $"{master.Remarks} | Cancelled: {reason}";

        await _masterRepo.UpdateAsync(master, true);
    }

    public async Task CloseAsync(string voucherNo, string? reason, CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Sale Order {voucherNo} not found.");

        if (master.Status == OrderStatus.Cancelled || master.Status == OrderStatus.Completed)
            throw new ConflictException($"Sale Order {voucherNo} is already {master.Status}.");

        master.Status = OrderStatus.Closed;
        if (!string.IsNullOrWhiteSpace(reason))
            master.Remarks = string.IsNullOrWhiteSpace(master.Remarks) ? $"Closed: {reason}" : $"{master.Remarks} | Closed: {reason}";

        await _masterRepo.UpdateAsync(master, true);
    }

    public async Task<string> ConvertToSaleAsync(
        string voucherNo,
        ConvertSaleOrderToSaleRequest request,
        CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Sale Order {voucherNo} not found.");

        if (master.Status != OrderStatus.Approved && master.Status != OrderStatus.PartiallyFulfilled)
            throw new ConflictException($"Sale Order {voucherNo} must be Approved before converting to Sale. Current status: {master.Status}.");

        if (request.Lines is null || request.Lines.Count == 0)
            throw new ConflictException("Select at least one line with quantity > 0 to convert.");

        var saleLines = new List<SaleLineRequest>();
        var deliveredPairs = new List<(string ItemId, decimal Qty)>();
        int seq = 1;

        foreach (var reqLine in request.Lines.Where(l => l.Qty > 0))
        {
            var orderLine = master.Details.FirstOrDefault(d => d.Seq == reqLine.Seq && d.ItemId == reqLine.ItemId)
                ?? master.Details.FirstOrDefault(d => d.ItemId == reqLine.ItemId)
                ?? throw new ConflictException($"Item {reqLine.ItemId} is not part of Sale Order {voucherNo}.");

            decimal remaining = orderLine.Qty - orderLine.FulfilledQty;
            if (reqLine.Qty > remaining)
                throw new ConflictException($"Requested qty ({reqLine.Qty}) exceeds remaining qty ({remaining}) for item {orderLine.ItemId}.");

            saleLines.Add(new SaleLineRequest
            {
                Seq = seq++,
                ItemId = orderLine.ItemId,
                Qty = reqLine.Qty,
                Rate = reqLine.Rate ?? orderLine.GrossRate,
                Discount = reqLine.Discount ?? orderLine.Discount,
                Carriage = reqLine.Carriage ?? orderLine.Carriage,
                QtyInPack = orderLine.QtyInPack,
                Packing = orderLine.Packing,
                SecUnit = orderLine.SecUnitId,
                SecQty = orderLine.SecQty,
                SecRate = orderLine.SecRate
            });

            orderLine.FulfilledQty += reqLine.Qty;
            deliveredPairs.Add((orderLine.ItemId, reqLine.Qty));
        }

        if (saleLines.Count == 0)
            throw new ConflictException("No lines with quantity > 0 were provided.");

        string? jobOrderVNo = request.JobOrderVNo;
        if (string.IsNullOrWhiteSpace(jobOrderVNo))
        {
            jobOrderVNo = await _jobOrderRepo.GetAll()
                .AsNoTracking()
                .Where(j => j.SaleOrderVNo == voucherNo && j.Status != JobOrderStatus.Cancelled)
                .Select(j => j.VNo)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var saleRequest = new SaleCreateRequest
        {
            Date = request.Date,
            Account = master.AccountId!,
            Description = request.Description ?? $"From Sale Order {voucherNo}",
            Narration = request.Narration ?? master.NarrationId,
            CashReceipt = request.CashReceipt,
            CashBack = request.CashBack,
            Payments = request.Payments,
            SaleOrderVNo = voucherNo,
            JobOrderVNo = jobOrderVNo,
            Lines = saleLines
        };

        string saleVNo = await _saleService.CreateAsync(saleRequest, cancellationToken);

        decimal totalQty = master.Details.Sum(d => d.Qty);
        decimal totalFulfilled = master.Details.Sum(d => d.FulfilledQty);
        master.Status = totalFulfilled >= totalQty ? OrderStatus.Completed : OrderStatus.PartiallyFulfilled;
        await _masterRepo.UpdateAsync(master, true);

        if (!string.IsNullOrWhiteSpace(jobOrderVNo))
        {
            await _syncService.OnJobOrderSaleDeliveredAsync(jobOrderVNo, saleVNo, voucherNo, deliveredPairs, cancellationToken);
        }

        return saleVNo;
    }

    public async Task<string> RecordAdvanceAsync(
        string voucherNo,
        RecordOrderAdvanceRequest request,
        CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Sale Order {voucherNo} not found.");

        if (request.Amount <= 0)
            throw new ConflictException("Advance amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(request.CashBankAccount))
            throw new ConflictException("Cash/Bank account is required.");

        var rvNo = await _receiptService.CreateAsync(new ReceiptCreateRequest
        {
            Date = request.Date,
            CashBankAccount = request.CashBankAccount,
            Narration = master.NarrationId,
            Lines =
            [
                new ReceiptLineRequest
                {
                    Seq = 1,
                    Account = master.AccountId!,
                    Amount = request.Amount,
                    CheckNum = request.CheckNum,
                    CheckDate = request.CheckDate,
                    Remarks = request.Remarks ?? $"Advance against Sale Order {voucherNo}"
                }
            ]
        }, cancellationToken);

        master.AdvanceAmount += request.Amount;
        master.AdvanceVoucherNo = string.IsNullOrWhiteSpace(master.AdvanceVoucherNo)
            ? rvNo
            : $"{master.AdvanceVoucherNo},{rvNo}";
        await _masterRepo.UpdateAsync(master, true);

        return rvNo;
    }

    private static (decimal GrossAmount, decimal LineDiscounts, List<SaleOrderDetail> Details) BuildDetails(
        string voucherNo,
        List<SaleOrderLineRequest> lines)
    {
        decimal gross = 0;
        decimal lineDiscounts = 0;
        var result = new List<SaleOrderDetail>();
        int seq = 1;

        foreach (var line in lines)
        {
            decimal lineGross = (line.Qty * line.GrossRate) + line.Carriage;
            decimal lineNet = lineGross - line.Discount;
            gross += lineGross;
            lineDiscounts += line.Discount;

            result.Add(new SaleOrderDetail
            {
                VType = VType,
                VNo = voucherNo,
                Seq = line.Seq > 0 ? line.Seq : seq,
                ItemId = line.ItemId,
                UnitId = line.UnitId,
                QtyInPack = line.QtyInPack,
                Packing = line.Packing,
                Qty = line.Qty,
                FulfilledQty = 0,
                GrossRate = line.GrossRate,
                Discount = line.Discount,
                Carriage = line.Carriage,
                Amount = lineNet,
                SecUnitId = line.SecUnitId,
                SecQty = line.SecQty,
                SecRate = line.SecRate,
                Remarks = line.Remarks
            });
            seq++;
        }

        return (gross, lineDiscounts, result);
    }

    private async Task<string> GenerateNextVoucherNoAsync(CancellationToken cancellationToken)
    {
        var existing = await _masterRepo.GetAll()
            .IgnoreQueryFilters([GlobalQueryFilterConstants.SoftDelete])
            .AsNoTracking()
            .Where(x => x.VType == VType)
            .Select(x => x.VNo)
            .ToListAsync(cancellationToken);

        int max = 0;
        foreach (var v in existing)
        {
            if (int.TryParse(v, out int num) && num > max)
                max = num;
        }

        return (max + 1).ToString("D5");
    }

    private string GetActorName() =>
        _currentUser.Username ?? _currentUser.Name ?? _currentUser.GetUserEmail() ?? "System";
}
