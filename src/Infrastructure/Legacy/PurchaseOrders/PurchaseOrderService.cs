using Microsoft.EntityFrameworkCore;
using Retailer.Application.Common.Exceptions;
using Retailer.Application.Common.Interfaces;
using Retailer.Application.Common.Models;
using Retailer.Application.Common.Persistence;
using Retailer.Application.Legacy.Common;
using Retailer.Application.Legacy.Payments;
using Retailer.Application.Legacy.PurchaseOrders;
using Retailer.Application.Legacy.Purchases;
using Retailer.Application.Legacy.SaleOrders;
using Retailer.Domain.Common.Enums;
using Retailer.Domain.Legacy;
using Retailer.Shared.Common.Constants;
using Retailer.Shared.Common;

namespace Retailer.Infrastructure.Legacy.PurchaseOrders;

internal class PurchaseOrderService : IPurchaseOrderService
{
    private const string VType = "PO";

    private readonly IRepository<PurchaseOrderMaster> _masterRepo;
    private readonly IRepository<PurchaseOrderDetail> _detailRepo;
    private readonly IRepository<PurchaseMaster> _purchaseMasterRepo;
    private readonly IPurchaseService _purchaseService;
    private readonly IPaymentService _paymentService;
    private readonly IOrderFulfillmentSyncService _syncService;
    private readonly ICurrentUser _currentUser;

    public PurchaseOrderService(
        IRepository<PurchaseOrderMaster> masterRepo,
        IRepository<PurchaseOrderDetail> detailRepo,
        IRepository<PurchaseMaster> purchaseMasterRepo,
        IPurchaseService purchaseService,
        IPaymentService paymentService,
        IOrderFulfillmentSyncService syncService,
        ICurrentUser currentUser)
    {
        _masterRepo = masterRepo;
        _detailRepo = detailRepo;
        _purchaseMasterRepo = purchaseMasterRepo;
        _purchaseService = purchaseService;
        _paymentService = paymentService;
        _syncService = syncService;
        _currentUser = currentUser;
    }

    public async Task<PaginationResponse<PurchaseOrderListItemResponse>> GetPagedListAsync(
        PurchaseOrderPagedListFilter filter,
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
        if (!string.IsNullOrWhiteSpace(filter.JobOrderVNo))
            query = query.Where(x => x.JobOrderVNo == filter.JobOrderVNo);
        if (filter.Status.HasValue)
            query = query.Where(x => x.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(x =>
                x.VNo.ToLower().Contains(term) ||
                (x.ReferenceNo != null && x.ReferenceNo.ToLower().Contains(term)) ||
                (x.JobOrderVNo != null && x.JobOrderVNo.ToLower().Contains(term)) ||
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

        var data = masters.Select(m =>
        {
            decimal totalQty = m.Details.Sum(d => d.Qty);
            decimal receivedQty = m.Details.Sum(d => d.ReceivedQty);
            int pct = totalQty > 0 ? (int)Math.Min(100, Math.Round((receivedQty / totalQty) * 100m)) : 0;

            return new PurchaseOrderListItemResponse
            {
                Id = m.Id,
                Date = m.VDate,
                VoucherNo = m.VNo,
                AccountId = m.AccountId,
                AccountTitle = m.Account?.Title ?? m.AccountId,
                ExpectedDate = m.ExpectedDate,
                ReferenceNo = m.ReferenceNo,
                JobOrderVNo = m.JobOrderVNo,
                Amount = m.Amount,
                Discount = m.Discount,
                NetAmount = m.NetAmount,
                AdvanceAmount = m.AdvanceAmount,
                AdvanceVoucherNo = m.AdvanceVoucherNo,
                Status = m.Status,
                TotalQty = totalQty,
                ReceivedQty = receivedQty,
                FulfillmentPercent = pct,
                ApprovedBy = m.ApprovedBy,
                ApprovedOn = m.ApprovedOn,
                CreatedBy = m.CreatedBy,
                CreatedOn = m.CreatedOn
            };
        }).ToList();

        return new PaginationResponse<PurchaseOrderListItemResponse>(data, totalCount, page, pageSize);
    }

    public async Task<PurchaseOrderDetailResponse> GetDetailAsync(string voucherNo, CancellationToken cancellationToken)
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
            ?? throw new NotFoundException($"Purchase Order {voucherNo} not found.");

        var linkedPurchases = await _purchaseMasterRepo.GetAll()
            .AsNoTracking()
            .Include(p => p.Account)
            .Where(p => p.VType == "PU" && p.PurchaseOrderVNo == voucherNo)
            .OrderByDescending(p => p.VDate)
            .ThenByDescending(p => p.VNo)
            .Select(p => new LinkedVoucherSummary
            {
                VType = p.VType,
                VNo = p.VNo,
                Date = p.VDate,
                AccountTitle = p.Account != null ? p.Account.Title : p.AccountId,
                Amount = p.Amount ?? 0
            })
            .ToListAsync(cancellationToken);

        decimal totalQty = master.Details.Sum(d => d.Qty);
        decimal receivedQty = master.Details.Sum(d => d.ReceivedQty);
        int pct = totalQty > 0 ? (int)Math.Min(100, Math.Round((receivedQty / totalQty) * 100m)) : 0;

        return new PurchaseOrderDetailResponse
        {
            Id = master.Id,
            Date = master.VDate,
            VoucherNo = master.VNo,
            AccountId = master.AccountId,
            AccountTitle = master.Account?.Title ?? master.AccountId,
            ExpectedDate = master.ExpectedDate,
            ReferenceNo = master.ReferenceNo,
            JobOrderVNo = master.JobOrderVNo,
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
            ReceivedQty = receivedQty,
            FulfillmentPercent = pct,
            ApprovedBy = master.ApprovedBy,
            ApprovedOn = master.ApprovedOn,
            Remarks = master.Remarks,
            CreatedBy = master.CreatedBy,
            CreatedOn = master.CreatedOn,
            Lines = master.Details.OrderBy(d => d.Seq).Select(d => new PurchaseOrderLineResponse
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
                ReceivedQty = d.ReceivedQty,
                Rate = d.Rate,
                AddLess = d.AddLess,
                Amount = d.Amount,
                SecUnitId = d.SecUnitId,
                SecQty = d.SecQty,
                SecRate = d.SecRate,
                Remarks = d.Remarks
            }).ToList(),
            LinkedPurchases = linkedPurchases
        };
    }

    public async Task<string> CreateAsync(PurchaseOrderCreateRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.AccountId))
            throw new ConflictException("Vendor account is required.");
        if (request.Lines is null || request.Lines.Count == 0)
            throw new ConflictException("At least one line item is required.");

        string voucherNo = await GenerateNextVoucherNoAsync(cancellationToken);

        var (grossAmount, details) = BuildDetails(voucherNo, request.Lines);
        decimal netAmount = grossAmount - request.Discount;

        var master = new PurchaseOrderMaster
        {
            VDate = request.Date,
            VTime = PakistanTime.CurrentTime,
            VType = VType,
            VNo = voucherNo,
            AccountId = request.AccountId,
            ExpectedDate = request.ExpectedDate,
            ReferenceNo = request.ReferenceNo,
            JobOrderVNo = request.JobOrderVNo,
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

    public async Task UpdateAsync(string voucherNo, PurchaseOrderUpdateRequest request, CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Purchase Order {voucherNo} not found.");

        if (master.Status != OrderStatus.Draft && master.Status != OrderStatus.Approved)
            throw new ConflictException($"Cannot edit Purchase Order {voucherNo} in status {master.Status}.");
        if (master.Details.Any(d => d.ReceivedQty > 0))
            throw new ConflictException("Cannot edit a Purchase Order that already has received goods.");

        if (request.Lines is null || request.Lines.Count == 0)
            throw new ConflictException("At least one line item is required.");

        await _detailRepo.DeleteRangeAsync(master.Details.ToList(), false);

        var (grossAmount, newDetails) = BuildDetails(voucherNo, request.Lines);
        foreach (var d in newDetails)
        {
            d.PurchaseOrderMasterId = master.Id;
        }

        master.VDate = request.Date;
        master.AccountId = request.AccountId;
        master.ExpectedDate = request.ExpectedDate;
        master.ReferenceNo = request.ReferenceNo;
        master.JobOrderVNo = request.JobOrderVNo;
        master.Descr = request.Descr;
        master.NarrationId = request.NarrationId;
        master.Amount = grossAmount;
        master.Discount = request.Discount;
        master.NetAmount = grossAmount - request.Discount;
        master.Remarks = request.Remarks;
        master.Details = newDetails;

        await _masterRepo.UpdateAsync(master, true);
    }

    public async Task DeleteAsync(string voucherNo, CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Purchase Order {voucherNo} not found.");

        if (master.Details.Any(d => d.ReceivedQty > 0))
            throw new ConflictException("Cannot delete a Purchase Order with received purchases. Delete the linked purchases first.");

        await _detailRepo.DeleteRangeAsync(master.Details.ToList(), false);
        await _masterRepo.DeleteAsync(master, true);
    }

    public async Task ApproveAsync(string voucherNo, CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Purchase Order {voucherNo} not found.");

        if (master.Status != OrderStatus.Draft)
            throw new ConflictException($"Only Draft Purchase Orders can be approved. Current status: {master.Status}.");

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
            ?? throw new NotFoundException($"Purchase Order {voucherNo} not found.");

        if (master.Details.Any(d => d.ReceivedQty > 0))
            throw new ConflictException("Cannot cancel a Purchase Order with existing receipts. Use Close instead.");

        master.Status = OrderStatus.Cancelled;
        if (!string.IsNullOrWhiteSpace(reason))
            master.Remarks = string.IsNullOrWhiteSpace(master.Remarks) ? $"Cancelled: {reason}" : $"{master.Remarks} | Cancelled: {reason}";

        await _masterRepo.UpdateAsync(master, true);
    }

    public async Task CloseAsync(string voucherNo, string? reason, CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Purchase Order {voucherNo} not found.");

        if (master.Status == OrderStatus.Cancelled || master.Status == OrderStatus.Completed)
            throw new ConflictException($"Purchase Order {voucherNo} is already {master.Status}.");

        master.Status = OrderStatus.Closed;
        if (!string.IsNullOrWhiteSpace(reason))
            master.Remarks = string.IsNullOrWhiteSpace(master.Remarks) ? $"Closed: {reason}" : $"{master.Remarks} | Closed: {reason}";

        await _masterRepo.UpdateAsync(master, true);
    }

    public async Task<string> ConvertToPurchaseAsync(
        string voucherNo,
        ConvertPurchaseOrderToPurchaseRequest request,
        CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Purchase Order {voucherNo} not found.");

        if (master.Status != OrderStatus.Approved && master.Status != OrderStatus.PartiallyFulfilled)
            throw new ConflictException($"Purchase Order {voucherNo} must be Approved before receiving goods. Current status: {master.Status}.");

        if (request.Lines is null || request.Lines.Count == 0)
            throw new ConflictException("Select at least one line with quantity > 0 to receive.");

        var purchaseLines = new List<PurchaseLineRequest>();
        var receivedPairs = new List<(string ItemId, decimal Qty)>();
        int seq = 1;

        foreach (var reqLine in request.Lines.Where(l => l.Qty > 0))
        {
            var orderLine = master.Details.FirstOrDefault(d => d.Seq == reqLine.Seq && d.ItemId == reqLine.ItemId)
                ?? master.Details.FirstOrDefault(d => d.ItemId == reqLine.ItemId)
                ?? throw new ConflictException($"Item {reqLine.ItemId} is not part of Purchase Order {voucherNo}.");

            decimal remaining = orderLine.Qty - orderLine.ReceivedQty;
            if (reqLine.Qty > remaining)
                throw new ConflictException($"Received qty ({reqLine.Qty}) exceeds remaining qty ({remaining}) for item {orderLine.ItemId}.");

            purchaseLines.Add(new PurchaseLineRequest
            {
                Seq = seq++,
                ItemId = orderLine.ItemId,
                Qty = reqLine.Qty,
                Rate = reqLine.Rate ?? orderLine.Rate,
                AddLess = reqLine.AddLess ?? orderLine.AddLess,
                QtyInPack = orderLine.QtyInPack,
                Packing = orderLine.Packing,
                SecUnit = orderLine.SecUnitId,
                SecQty = orderLine.SecQty,
                SecRate = orderLine.SecRate
            });

            orderLine.ReceivedQty += reqLine.Qty;
            receivedPairs.Add((orderLine.ItemId, reqLine.Qty));
        }

        if (purchaseLines.Count == 0)
            throw new ConflictException("No lines with quantity > 0 were provided.");

        var purchaseRequest = new PurchaseCreateRequest
        {
            Date = request.Date,
            Account = master.AccountId!,
            Description = request.Description ?? $"From Purchase Order {voucherNo}",
            Narration = request.Narration ?? master.NarrationId,
            CashPaid = request.CashPaid,
            CashBack = request.CashBack,
            Payments = request.Payments,
            PurchaseOrderVNo = voucherNo,
            JobOrderVNo = master.JobOrderVNo,
            Lines = purchaseLines
        };

        string purchaseVNo = await _purchaseService.CreateAsync(purchaseRequest, cancellationToken);

        decimal totalQty = master.Details.Sum(d => d.Qty);
        decimal totalReceived = master.Details.Sum(d => d.ReceivedQty);
        master.Status = totalReceived >= totalQty ? OrderStatus.Completed : OrderStatus.PartiallyFulfilled;
        await _masterRepo.UpdateAsync(master, true);

        if (!string.IsNullOrWhiteSpace(master.JobOrderVNo))
        {
            await _syncService.OnJobOrderPurchaseReceivedAsync(master.JobOrderVNo, purchaseVNo, voucherNo, receivedPairs, cancellationToken);
        }

        return purchaseVNo;
    }

    public async Task<string> RecordAdvanceAsync(
        string voucherNo,
        RecordOrderAdvanceRequest request,
        CancellationToken cancellationToken)
    {
        var master = await _masterRepo.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Purchase Order {voucherNo} not found.");

        if (request.Amount <= 0)
            throw new ConflictException("Advance amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(request.CashBankAccount))
            throw new ConflictException("Cash/Bank account is required.");

        var pvNo = await _paymentService.CreateAsync(new PaymentCreateRequest
        {
            Date = request.Date,
            CashBankAccount = request.CashBankAccount,
            Narration = master.NarrationId,
            Lines =
            [
                new PaymentLineRequest
                {
                    Seq = 1,
                    Account = master.AccountId!,
                    Amount = request.Amount,
                    CheckNum = request.CheckNum,
                    CheckDate = request.CheckDate,
                    Remarks = request.Remarks ?? $"Advance against Purchase Order {voucherNo}"
                }
            ]
        }, cancellationToken);

        master.AdvanceAmount += request.Amount;
        master.AdvanceVoucherNo = string.IsNullOrWhiteSpace(master.AdvanceVoucherNo)
            ? pvNo
            : $"{master.AdvanceVoucherNo},{pvNo}";
        await _masterRepo.UpdateAsync(master, true);

        return pvNo;
    }

    private static (decimal GrossAmount, List<PurchaseOrderDetail> Details) BuildDetails(
        string voucherNo,
        List<PurchaseOrderLineRequest> lines)
    {
        decimal gross = 0;
        var result = new List<PurchaseOrderDetail>();
        int seq = 1;

        foreach (var line in lines)
        {
            decimal lineAmount = (line.Qty * line.Rate) + line.AddLess;
            gross += lineAmount;

            result.Add(new PurchaseOrderDetail
            {
                VType = VType,
                VNo = voucherNo,
                Seq = line.Seq > 0 ? line.Seq : seq,
                ItemId = line.ItemId,
                UnitId = line.UnitId,
                QtyInPack = line.QtyInPack,
                Packing = line.Packing,
                Qty = line.Qty,
                ReceivedQty = 0,
                Rate = line.Rate,
                AddLess = line.AddLess,
                Amount = lineAmount,
                SecUnitId = line.SecUnitId,
                SecQty = line.SecQty,
                SecRate = line.SecRate,
                Remarks = line.Remarks
            });
            seq++;
        }

        return (gross, result);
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
