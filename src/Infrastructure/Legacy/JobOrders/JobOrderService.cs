using Microsoft.EntityFrameworkCore;
using Retailer.Application.Common.Exceptions;
using Retailer.Application.Common.Interfaces;
using Retailer.Application.Common.Models;
using Retailer.Application.Common.Persistence;
using Retailer.Application.Legacy.Common;
using Retailer.Application.Legacy.JobOrders;
using Retailer.Application.Legacy.PurchaseOrders;
using Retailer.Application.Legacy.SaleOrders;
using Retailer.Application.Legacy.Sales;
using Retailer.Domain.Common.Enums;
using Retailer.Domain.Legacy;
using Retailer.Shared.Common.Constants;
using Retailer.Shared.Common;

namespace Retailer.Infrastructure.Legacy.JobOrders;

internal class JobOrderService : IJobOrderService
{
    private const string VType = "JO";

    private readonly IRepository<JobOrder> _jobOrderRepo;
    private readonly IRepository<JobOrderItem> _itemRepo;
    private readonly IRepository<JobOrderProgressLog> _logRepo;
    private readonly IRepository<JobOrderExpense> _expenseRepo;
    private readonly IRepository<SaleOrderMaster> _saleOrderRepo;
    private readonly IRepository<PurchaseOrderMaster> _purchaseOrderRepo;
    private readonly IRepository<PurchaseMaster> _purchaseMasterRepo;
    private readonly IRepository<SaleMaster> _saleMasterRepo;
    private readonly IPurchaseOrderService _purchaseOrderService;
    private readonly ISaleOrderService _saleOrderService;
    private readonly ISaleService _saleService;
    private readonly IOrderFulfillmentSyncService _syncService;
    private readonly ICurrentUser _currentUser;

    public JobOrderService(
        IRepository<JobOrder> jobOrderRepo,
        IRepository<JobOrderItem> itemRepo,
        IRepository<JobOrderProgressLog> logRepo,
        IRepository<JobOrderExpense> expenseRepo,
        IRepository<SaleOrderMaster> saleOrderRepo,
        IRepository<PurchaseOrderMaster> purchaseOrderRepo,
        IRepository<PurchaseMaster> purchaseMasterRepo,
        IRepository<SaleMaster> saleMasterRepo,
        IPurchaseOrderService purchaseOrderService,
        ISaleOrderService saleOrderService,
        ISaleService saleService,
        IOrderFulfillmentSyncService syncService,
        ICurrentUser currentUser)
    {
        _jobOrderRepo = jobOrderRepo;
        _itemRepo = itemRepo;
        _logRepo = logRepo;
        _expenseRepo = expenseRepo;
        _saleOrderRepo = saleOrderRepo;
        _purchaseOrderRepo = purchaseOrderRepo;
        _purchaseMasterRepo = purchaseMasterRepo;
        _saleMasterRepo = saleMasterRepo;
        _purchaseOrderService = purchaseOrderService;
        _saleOrderService = saleOrderService;
        _saleService = saleService;
        _syncService = syncService;
        _currentUser = currentUser;
    }

    public async Task<PaginationResponse<JobOrderListItemResponse>> GetPagedListAsync(
        JobOrderPagedListFilter filter,
        CancellationToken cancellationToken)
    {
        var query = _jobOrderRepo.GetAll()
            .AsNoTracking()
            .Include(x => x.CustomerAccount)
            .Include(x => x.AssignedTo)
            .Include(x => x.Details)
            .Include(x => x.Expenses)
            .Where(x => x.VType == VType);

        if (filter.FromDate.HasValue)
            query = query.Where(x => x.VDate >= filter.FromDate.Value);
        if (filter.ToDate.HasValue)
            query = query.Where(x => x.VDate <= filter.ToDate.Value);
        if (!string.IsNullOrWhiteSpace(filter.CustomerAccountId))
            query = query.Where(x => x.CustomerAccountId == filter.CustomerAccountId);
        if (!string.IsNullOrWhiteSpace(filter.AssignedToHrId))
            query = query.Where(x => x.AssignedToHrId == filter.AssignedToHrId);
        if (!string.IsNullOrWhiteSpace(filter.SaleOrderVNo))
            query = query.Where(x => x.SaleOrderVNo == filter.SaleOrderVNo);
        if (!string.IsNullOrWhiteSpace(filter.CurrentStage))
            query = query.Where(x => x.CurrentStage == filter.CurrentStage);
        if (filter.Status.HasValue)
            query = query.Where(x => x.Status == filter.Status.Value);
        if (filter.Priority.HasValue)
            query = query.Where(x => x.Priority == filter.Priority.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim().ToLower();
            query = query.Where(x =>
                x.VNo.ToLower().Contains(term) ||
                x.Title.ToLower().Contains(term) ||
                (x.SaleOrderVNo != null && x.SaleOrderVNo.ToLower().Contains(term)) ||
                (x.CustomerAccount != null && x.CustomerAccount.Title.ToLower().Contains(term)));
        }

        int totalCount = await query.CountAsync(cancellationToken);
        int page = filter.PageNumber > 0 ? filter.PageNumber : 1;
        int pageSize = filter.PageSize > 0 ? filter.PageSize : 20;

        var items = await query
            .OrderByDescending(x => x.VDate)
            .ThenByDescending(x => x.VNo)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var data = items.Select(MapListItem).ToList();
        return new PaginationResponse<JobOrderListItemResponse>(data, totalCount, page, pageSize);
    }

    public async Task<JobOrderDetailResponse> GetDetailAsync(string voucherNo, CancellationToken cancellationToken)
    {
        var jo = await _jobOrderRepo.GetAll()
            .AsNoTracking()
            .Include(x => x.CustomerAccount)
            .Include(x => x.AssignedTo)
            .Include(x => x.Details)
                .ThenInclude(d => d.Item)
            .Include(x => x.Details)
                .ThenInclude(d => d.Unit)
            .Include(x => x.ProgressLogs)
            .Include(x => x.Expenses)
                .ThenInclude(e => e.ExpenseAccount)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Job Order {voucherNo} not found.");

        var linkedPos = await _purchaseOrderRepo.GetAll()
            .AsNoTracking()
            .Include(p => p.Account)
            .Where(p => p.VType == "PO" && p.JobOrderVNo == voucherNo)
            .OrderByDescending(p => p.VDate)
            .Select(p => new LinkedVoucherSummary
            {
                VType = p.VType,
                VNo = p.VNo,
                Date = p.VDate,
                AccountTitle = p.Account != null ? p.Account.Title : p.AccountId,
                Amount = p.NetAmount,
                Status = p.Status.ToString()
            })
            .ToListAsync(cancellationToken);

        var linkedPurchases = await _purchaseMasterRepo.GetAll()
            .AsNoTracking()
            .Include(p => p.Account)
            .Where(p => p.VType == "PU" && p.JobOrderVNo == voucherNo)
            .OrderByDescending(p => p.VDate)
            .Select(p => new LinkedVoucherSummary
            {
                VType = p.VType,
                VNo = p.VNo,
                Date = p.VDate,
                AccountTitle = p.Account != null ? p.Account.Title : p.AccountId,
                Amount = p.Amount ?? 0
            })
            .ToListAsync(cancellationToken);

        var linkedSales = await _saleMasterRepo.GetAll()
            .AsNoTracking()
            .Include(s => s.Account)
            .Where(s => s.VType == "SL" && (s.JobOrderVNo == voucherNo || (jo.SaleOrderVNo != null && s.SaleOrderVNo == jo.SaleOrderVNo)))
            .OrderByDescending(s => s.VDate)
            .Select(s => new LinkedVoucherSummary
            {
                VType = s.VType,
                VNo = s.VNo,
                Date = s.VDate,
                AccountTitle = s.Account != null ? s.Account.Title : s.AccountId,
                Amount = s.NetAmount ?? s.Amount ?? 0
            })
            .ToListAsync(cancellationToken);

        var listItem = MapListItem(jo);

        return new JobOrderDetailResponse
        {
            Id = listItem.Id,
            Date = listItem.Date,
            VoucherNo = listItem.VoucherNo,
            Title = listItem.Title,
            CustomerAccountId = listItem.CustomerAccountId,
            CustomerName = listItem.CustomerName,
            SaleOrderVNo = listItem.SaleOrderVNo,
            AssignedToHrId = listItem.AssignedToHrId,
            AssignedToName = listItem.AssignedToName,
            Priority = listItem.Priority,
            StartDate = listItem.StartDate,
            TargetDeliveryDate = listItem.TargetDeliveryDate,
            ActualDeliveryDate = listItem.ActualDeliveryDate,
            Status = listItem.Status,
            CurrentStage = listItem.CurrentStage,
            ProgressPercent = listItem.ProgressPercent,
            TotalOrderedQty = listItem.TotalOrderedQty,
            TotalProcuredQty = listItem.TotalProcuredQty,
            TotalReceivedQty = listItem.TotalReceivedQty,
            TotalDeliveredQty = listItem.TotalDeliveredQty,
            EstimatedRevenue = listItem.EstimatedRevenue,
            EstimatedCost = listItem.EstimatedCost,
            TotalExpenses = listItem.TotalExpenses,
            ApprovedBy = listItem.ApprovedBy,
            ApprovedOn = listItem.ApprovedOn,
            CreatedBy = listItem.CreatedBy,
            CreatedOn = listItem.CreatedOn,
            Remarks = jo.Remarks,
            Items = jo.Details.OrderBy(d => d.Seq).Select(d => new JobOrderItemResponse
            {
                Id = d.Id,
                Seq = d.Seq,
                ItemId = d.ItemId,
                ItemName = d.Item?.Title ?? d.ItemId,
                ItemCode = d.Item?.ItemKey ?? d.Item?.Barcode,
                UnitId = d.UnitId,
                UnitTitle = d.Unit?.Title,
                OrderedQty = d.OrderedQty,
                ProcuredQty = d.ProcuredQty,
                ReceivedQty = d.ReceivedQty,
                DeliveredQty = d.DeliveredQty,
                SaleRate = d.SaleRate,
                EstimatedCostRate = d.EstimatedCostRate,
                Remarks = d.Remarks
            }).ToList(),
            ProgressLogs = jo.ProgressLogs.OrderByDescending(l => l.LogDate).ThenByDescending(l => l.Id).Select(l => new JobOrderProgressLogResponse
            {
                Id = l.Id,
                LogDate = l.LogDate,
                Stage = l.Stage,
                ProgressPercent = l.ProgressPercent,
                EventType = l.EventType,
                LinkedVType = l.LinkedVType,
                LinkedVNo = l.LinkedVNo,
                Remarks = l.Remarks,
                LoggedBy = l.LoggedBy
            }).ToList(),
            Expenses = jo.Expenses.OrderBy(e => e.Seq).Select(e => new JobOrderExpenseResponse
            {
                Id = e.Id,
                Seq = e.Seq,
                Title = e.Title,
                ExpenseAccountId = e.ExpenseAccountId,
                ExpenseAccountTitle = e.ExpenseAccount?.Title,
                Amount = e.Amount,
                VoucherNo = e.VoucherNo,
                Remarks = e.Remarks
            }).ToList(),
            LinkedPurchaseOrders = linkedPos,
            LinkedPurchases = linkedPurchases,
            LinkedSales = linkedSales
        };
    }

    public async Task<string> CreateAsync(JobOrderCreateRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ConflictException("Job Order title is required.");

        string voucherNo = await GenerateNextVoucherNoAsync(cancellationToken);
        string initialStage = string.IsNullOrWhiteSpace(request.CurrentStage) ? "Order Confirmed" : request.CurrentStage.Trim();

        var details = request.Items.Select((item, idx) => new JobOrderItem
        {
            VType = VType,
            VNo = voucherNo,
            Seq = item.Seq > 0 ? item.Seq : idx + 1,
            ItemId = item.ItemId,
            UnitId = item.UnitId,
            OrderedQty = item.OrderedQty,
            SaleRate = item.SaleRate,
            EstimatedCostRate = item.EstimatedCostRate,
            Remarks = item.Remarks
        }).ToList();

        var expenses = request.Expenses.Select((exp, idx) => new JobOrderExpense
        {
            Seq = exp.Seq > 0 ? exp.Seq : idx + 1,
            Title = exp.Title,
            ExpenseAccountId = exp.ExpenseAccountId,
            Amount = exp.Amount,
            VoucherNo = exp.VoucherNo,
            Remarks = exp.Remarks
        }).ToList();

        var jo = new JobOrder
        {
            VDate = request.Date,
            VTime = PakistanTime.CurrentTime,
            VType = VType,
            VNo = voucherNo,
            Title = request.Title.Trim(),
            CustomerAccountId = request.CustomerAccountId,
            SaleOrderVNo = request.SaleOrderVNo,
            AssignedToHrId = request.AssignedToHrId,
            Priority = request.Priority,
            StartDate = request.StartDate ?? request.Date,
            TargetDeliveryDate = request.TargetDeliveryDate,
            Status = JobOrderStatus.Draft,
            CurrentStage = initialStage,
            ProgressPercent = 0,
            Remarks = request.Remarks,
            Details = details,
            Expenses = expenses,
            ProgressLogs =
            [
                new JobOrderProgressLog
                {
                    LogDate = PakistanTime.Now,
                    Stage = initialStage,
                    ProgressPercent = 0,
                    EventType = "Created",
                    LinkedVType = !string.IsNullOrWhiteSpace(request.SaleOrderVNo) ? "SO" : null,
                    LinkedVNo = request.SaleOrderVNo,
                    Remarks = !string.IsNullOrWhiteSpace(request.SaleOrderVNo)
                        ? $"Job Order created from Sale Order {request.SaleOrderVNo}."
                        : "Job Order created.",
                    LoggedBy = GetActorName()
                }
            ]
        };

        await _jobOrderRepo.AddAsync(jo, true);
        return voucherNo;
    }

    public async Task<string> CreateFromSaleOrderAsync(
        string saleOrderVNo,
        CreateJobOrderFromSaleOrderRequest? request,
        CancellationToken cancellationToken)
    {
        var so = await _saleOrderRepo.GetAll()
            .AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == "SO" && x.VNo == saleOrderVNo, cancellationToken)
            ?? throw new NotFoundException($"Sale Order {saleOrderVNo} not found.");

        if (so.Status == OrderStatus.Cancelled)
            throw new ConflictException("Cannot create a Job Order from a cancelled Sale Order.");

        var existingJo = await _jobOrderRepo.GetAll()
            .AsNoTracking()
            .Where(j => j.SaleOrderVNo == saleOrderVNo && j.Status != JobOrderStatus.Cancelled)
            .Select(j => j.VNo)
            .FirstOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(existingJo))
            throw new ConflictException($"Sale Order {saleOrderVNo} already has an active Job Order ({existingJo}).");

        var createReq = new JobOrderCreateRequest
        {
            Date = PakistanTime.Today,
            Title = !string.IsNullOrWhiteSpace(request?.Title)
                ? request.Title
                : $"Fulfillment for SO-{so.VNo} ({so.Account?.Title ?? so.AccountId})",
            CustomerAccountId = so.AccountId,
            SaleOrderVNo = so.VNo,
            AssignedToHrId = request?.AssignedToHrId,
            Priority = request?.Priority ?? JobOrderPriority.Normal,
            StartDate = request?.StartDate ?? PakistanTime.Today,
            TargetDeliveryDate = request?.TargetDeliveryDate ?? so.ExpectedDeliveryDate,
            CurrentStage = "Order Confirmed",
            Remarks = request?.Remarks ?? so.Remarks,
            Items = so.Details.OrderBy(d => d.Seq).Select(d => new JobOrderItemRequest
            {
                Seq = d.Seq,
                ItemId = d.ItemId,
                UnitId = d.UnitId,
                OrderedQty = d.Qty,
                SaleRate = d.GrossRate,
                EstimatedCostRate = 0,
                Remarks = d.Remarks
            }).ToList()
        };

        string joVNo = await CreateAsync(createReq, cancellationToken);

        // If the SO is already approved and has partial deliveries, sync those DeliveredQtys
        if (so.Status == OrderStatus.Approved || so.Status == OrderStatus.PartiallyFulfilled)
        {
            var createdJo = await _jobOrderRepo.GetAll()
                .Include(j => j.Details)
                .FirstAsync(j => j.VType == VType && j.VNo == joVNo, cancellationToken);

            createdJo.Status = JobOrderStatus.Approved;
            createdJo.ApprovedBy = GetActorName();
            createdJo.ApprovedOn = PakistanTime.Now;

            foreach (var d in createdJo.Details)
            {
                var soLine = so.Details.FirstOrDefault(l => l.Seq == d.Seq && l.ItemId == d.ItemId);
                if (soLine is not null && soLine.FulfilledQty > 0)
                {
                    d.DeliveredQty = soLine.FulfilledQty;
                    createdJo.Status = JobOrderStatus.InProgress;
                }
            }

            await _jobOrderRepo.UpdateAsync(createdJo, true);
        }

        return joVNo;
    }

    public async Task<string> CreateFromPurchaseOrderAsync(
        string purchaseOrderVNo,
        CreateJobOrderFromPurchaseOrderRequest? request,
        CancellationToken cancellationToken)
    {
        var po = await _purchaseOrderRepo.GetAll()
            .Include(x => x.Account)
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == "PO" && x.VNo == purchaseOrderVNo, cancellationToken)
            ?? throw new NotFoundException($"Purchase Order {purchaseOrderVNo} not found.");

        if (po.Status == OrderStatus.Cancelled)
            throw new ConflictException("Cannot create a Job Order from a cancelled Purchase Order.");

        if (!string.IsNullOrWhiteSpace(po.JobOrderVNo))
            throw new ConflictException($"Purchase Order {purchaseOrderVNo} is already linked to Job Order {po.JobOrderVNo}.");

        decimal totalQty = po.Details.Sum(d => d.Qty);
        decimal totalReceived = po.Details.Sum(d => d.ReceivedQty);
        string initialStage = totalQty > 0 && totalReceived >= totalQty
            ? "Goods Received"
            : "Procurement / PO Raised";

        string voucherNo = await GenerateNextVoucherNoAsync(cancellationToken);
        int initialProgress = totalQty > 0
            ? (int)Math.Min(40, Math.Round((totalReceived / totalQty) * 40m))
            : 0;

        bool isApprovedOrActive = po.Status == OrderStatus.Approved ||
                                  po.Status == OrderStatus.PartiallyFulfilled ||
                                  po.Status == OrderStatus.Completed;

        var jo = new JobOrder
        {
            VDate = PakistanTime.Today,
            VTime = PakistanTime.CurrentTime,
            VType = VType,
            VNo = voucherNo,
            Title = !string.IsNullOrWhiteSpace(request?.Title)
                ? request.Title.Trim()
                : $"Procurement & Fulfillment for PO-{po.VNo} ({po.Account?.Title ?? po.AccountId})",
            CustomerAccountId = request?.CustomerAccountId,
            AssignedToHrId = request?.AssignedToHrId,
            Priority = request?.Priority ?? JobOrderPriority.Normal,
            StartDate = request?.StartDate ?? PakistanTime.Today,
            TargetDeliveryDate = request?.TargetDeliveryDate ?? po.ExpectedDate,
            Status = isApprovedOrActive ? JobOrderStatus.InProgress : JobOrderStatus.Draft,
            CurrentStage = initialStage,
            ProgressPercent = initialProgress,
            ApprovedBy = isApprovedOrActive ? GetActorName() : null,
            ApprovedOn = isApprovedOrActive ? PakistanTime.Now : null,
            Remarks = request?.Remarks ?? po.Remarks,
            Details = po.Details.OrderBy(d => d.Seq).Select(d => new JobOrderItem
            {
                VType = VType,
                VNo = voucherNo,
                Seq = d.Seq,
                ItemId = d.ItemId,
                UnitId = d.UnitId,
                OrderedQty = d.Qty,
                ProcuredQty = d.Qty,
                ReceivedQty = d.ReceivedQty,
                DeliveredQty = 0,
                SaleRate = 0,
                EstimatedCostRate = d.Rate,
                Remarks = d.Remarks
            }).ToList(),
            ProgressLogs =
            [
                new JobOrderProgressLog
                {
                    LogDate = PakistanTime.Now,
                    Stage = initialStage,
                    ProgressPercent = initialProgress,
                    EventType = "Created",
                    LinkedVType = "PO",
                    LinkedVNo = po.VNo,
                    Remarks = $"Job Order created from Purchase Order {po.VNo}.",
                    LoggedBy = GetActorName()
                }
            ]
        };

        await _jobOrderRepo.AddAsync(jo, false);

        po.JobOrderVNo = voucherNo;
        await _purchaseOrderRepo.UpdateAsync(po, false);

        // Link any already-received purchases from this PO to the new Job Order
        var existingPurchases = await _purchaseMasterRepo.GetAll()
            .Where(p => p.VType == "PU" && p.PurchaseOrderVNo == purchaseOrderVNo && p.JobOrderVNo == null)
            .ToListAsync(cancellationToken);

        foreach (var pu in existingPurchases)
        {
            pu.JobOrderVNo = voucherNo;
            await _purchaseMasterRepo.UpdateAsync(pu, false);
        }

        await _jobOrderRepo.SaveChangesAsync(cancellationToken);
        return voucherNo;
    }

    public async Task UpdateAsync(string voucherNo, JobOrderUpdateRequest request, CancellationToken cancellationToken)
    {
        var jo = await _jobOrderRepo.GetAll()
            .Include(x => x.Details)
            .Include(x => x.Expenses)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Job Order {voucherNo} not found.");

        if (jo.Status == JobOrderStatus.Cancelled || jo.Status == JobOrderStatus.Closed)
            throw new ConflictException($"Cannot edit Job Order {voucherNo} in status {jo.Status}.");

        jo.VDate = request.Date;
        jo.Title = request.Title.Trim();
        jo.CustomerAccountId = request.CustomerAccountId;
        jo.AssignedToHrId = request.AssignedToHrId;
        jo.Priority = request.Priority;
        jo.StartDate = request.StartDate;
        jo.TargetDeliveryDate = request.TargetDeliveryDate;
        jo.Remarks = request.Remarks;

        // Preserve procured/received/delivered progress on matching items when editing
        var existingByItem = jo.Details
            .GroupBy(d => d.ItemId)
            .ToDictionary(g => g.Key, g => g.First());

        await _itemRepo.DeleteRangeAsync(jo.Details.ToList(), false);
        var newDetails = request.Items.Select((item, idx) =>
        {
            existingByItem.TryGetValue(item.ItemId, out var prev);
            return new JobOrderItem
            {
                JobOrderId = jo.Id,
                VType = VType,
                VNo = voucherNo,
                Seq = item.Seq > 0 ? item.Seq : idx + 1,
                ItemId = item.ItemId,
                UnitId = item.UnitId,
                OrderedQty = item.OrderedQty,
                ProcuredQty = prev?.ProcuredQty ?? 0,
                ReceivedQty = prev?.ReceivedQty ?? 0,
                DeliveredQty = prev?.DeliveredQty ?? 0,
                SaleRate = item.SaleRate,
                EstimatedCostRate = item.EstimatedCostRate,
                Remarks = item.Remarks
            };
        }).ToList();
        jo.Details = newDetails;

        await _expenseRepo.DeleteRangeAsync(jo.Expenses.ToList(), false);
        jo.Expenses = request.Expenses.Select((exp, idx) => new JobOrderExpense
        {
            JobOrderId = jo.Id,
            Seq = exp.Seq > 0 ? exp.Seq : idx + 1,
            Title = exp.Title,
            ExpenseAccountId = exp.ExpenseAccountId,
            Amount = exp.Amount,
            VoucherNo = exp.VoucherNo,
            Remarks = exp.Remarks
        }).ToList();

        await _jobOrderRepo.UpdateAsync(jo, true);
    }

    public async Task DeleteAsync(string voucherNo, CancellationToken cancellationToken)
    {
        var jo = await _jobOrderRepo.GetAll()
            .Include(x => x.Details)
            .Include(x => x.ProgressLogs)
            .Include(x => x.Expenses)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Job Order {voucherNo} not found.");

        bool hasLinkedPo = await _purchaseOrderRepo.GetAll()
            .AnyAsync(p => p.JobOrderVNo == voucherNo && p.Status != OrderStatus.Cancelled, cancellationToken);
        if (hasLinkedPo)
            throw new ConflictException("Cannot delete a Job Order with linked Purchase Orders.");

        if (jo.Details.Any(d => d.ReceivedQty > 0 || d.DeliveredQty > 0))
            throw new ConflictException("Cannot delete a Job Order that has received or delivered goods.");

        await _logRepo.DeleteRangeAsync(jo.ProgressLogs.ToList(), false);
        await _expenseRepo.DeleteRangeAsync(jo.Expenses.ToList(), false);
        await _itemRepo.DeleteRangeAsync(jo.Details.ToList(), false);
        await _jobOrderRepo.DeleteAsync(jo, true);
    }

    public async Task ApproveAsync(string voucherNo, CancellationToken cancellationToken)
    {
        var jo = await _jobOrderRepo.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Job Order {voucherNo} not found.");

        if (jo.Status != JobOrderStatus.Draft)
            throw new ConflictException($"Only Draft Job Orders can be approved. Current status: {jo.Status}.");

        jo.Status = JobOrderStatus.Approved;
        jo.ApprovedBy = GetActorName();
        jo.ApprovedOn = PakistanTime.Now;
        await _jobOrderRepo.UpdateAsync(jo, false);

        await _logRepo.AddAsync(new JobOrderProgressLog
        {
            JobOrderId = jo.Id,
            LogDate = PakistanTime.Now,
            Stage = jo.CurrentStage,
            ProgressPercent = jo.ProgressPercent,
            EventType = "Approved",
            Remarks = "Job Order approved.",
            LoggedBy = GetActorName()
        }, true);
    }

    public async Task UpdateStageAsync(
        string voucherNo,
        JobOrderStageUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var jo = await _jobOrderRepo.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Job Order {voucherNo} not found.");

        if (jo.Status == JobOrderStatus.Cancelled)
            throw new ConflictException("Cannot update a cancelled Job Order.");

        string newStage = string.IsNullOrWhiteSpace(request.Stage) ? jo.CurrentStage : request.Stage.Trim();
        int newPct = request.ProgressPercent.HasValue
            ? Math.Clamp(request.ProgressPercent.Value, 0, 100)
            : jo.ProgressPercent;

        jo.CurrentStage = newStage;
        jo.ProgressPercent = newPct;

        if (request.Status.HasValue)
        {
            jo.Status = request.Status.Value;
        }
        else if (newPct >= 100)
        {
            jo.Status = JobOrderStatus.Completed;
            jo.ActualDeliveryDate ??= PakistanTime.Today;
        }
        else if (jo.Status == JobOrderStatus.Approved)
        {
            jo.Status = JobOrderStatus.InProgress;
        }

        await _jobOrderRepo.UpdateAsync(jo, false);

        await _logRepo.AddAsync(new JobOrderProgressLog
        {
            JobOrderId = jo.Id,
            LogDate = PakistanTime.Now,
            Stage = newStage,
            ProgressPercent = newPct,
            EventType = "StageUpdate",
            Remarks = request.Remarks ?? $"Stage updated to '{newStage}' ({newPct}%).",
            LoggedBy = GetActorName()
        }, true);
    }

    public async Task<string> CreatePurchaseOrderAsync(
        string voucherNo,
        CreatePoFromJobOrderRequest request,
        CancellationToken cancellationToken)
    {
        var jo = await _jobOrderRepo.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Job Order {voucherNo} not found.");

        if (jo.Status == JobOrderStatus.Draft || jo.Status == JobOrderStatus.Cancelled || jo.Status == JobOrderStatus.Closed)
            throw new ConflictException($"Job Order {voucherNo} must be Approved or In Progress to raise a Purchase Order.");

        if (request.Lines is null || request.Lines.Count == 0)
            throw new ConflictException("Select at least one item to procure.");

        var poLines = request.Lines.Where(l => l.Qty > 0).Select((l, idx) => new PurchaseOrderLineRequest
        {
            Seq = idx + 1,
            ItemId = l.ItemId,
            UnitId = l.UnitId,
            Qty = l.Qty,
            Rate = l.Rate,
            Remarks = l.Remarks
        }).ToList();

        if (poLines.Count == 0)
            throw new ConflictException("No lines with quantity > 0 were provided.");

        string poVNo = await _purchaseOrderService.CreateAsync(new PurchaseOrderCreateRequest
        {
            Date = request.Date,
            AccountId = request.VendorAccountId,
            ExpectedDate = request.ExpectedDate,
            ReferenceNo = request.ReferenceNo ?? $"JO-{voucherNo}",
            JobOrderVNo = voucherNo,
            Descr = $"Procurement for Job Order {voucherNo}",
            Remarks = request.Remarks,
            Lines = poLines
        }, cancellationToken);

        if (request.AutoApprove)
        {
            await _purchaseOrderService.ApproveAsync(poVNo, cancellationToken);
        }

        // Update ProcuredQty on JobOrder items
        foreach (var line in poLines)
        {
            var joItem = jo.Details.FirstOrDefault(d => d.ItemId == line.ItemId);
            if (joItem is not null)
            {
                joItem.ProcuredQty += line.Qty;
                if (joItem.EstimatedCostRate == 0 && line.Rate > 0)
                    joItem.EstimatedCostRate = line.Rate;
            }
        }

        if (jo.Status == JobOrderStatus.Approved)
            jo.Status = JobOrderStatus.InProgress;
        if (jo.CurrentStage == "Order Confirmed")
            jo.CurrentStage = "Procurement / PO Raised";

        await _jobOrderRepo.UpdateAsync(jo, false);

        await _logRepo.AddAsync(new JobOrderProgressLog
        {
            JobOrderId = jo.Id,
            LogDate = PakistanTime.Now,
            Stage = jo.CurrentStage,
            ProgressPercent = jo.ProgressPercent,
            EventType = "POCreated",
            LinkedVType = "PO",
            LinkedVNo = poVNo,
            Remarks = $"Purchase Order {poVNo} raised for {poLines.Sum(l => l.Qty):G29} units.",
            LoggedBy = GetActorName()
        }, true);

        return poVNo;
    }

    public async Task<string> ConvertToSaleAsync(
        string voucherNo,
        ConvertJobOrderToSaleRequest request,
        CancellationToken cancellationToken)
    {
        var jo = await _jobOrderRepo.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken)
            ?? throw new NotFoundException($"Job Order {voucherNo} not found.");

        if (jo.Status == JobOrderStatus.Draft || jo.Status == JobOrderStatus.Cancelled || jo.Status == JobOrderStatus.Closed)
            throw new ConflictException($"Job Order {voucherNo} must be Approved or In Progress before delivery/billing.");

        // If linked to an SO, delegate to ISaleOrderService so SO FulfilledQty stays in sync too!
        if (!string.IsNullOrWhiteSpace(jo.SaleOrderVNo))
        {
            return await _saleOrderService.ConvertToSaleAsync(jo.SaleOrderVNo, new ConvertSaleOrderToSaleRequest
            {
                Date = request.Date,
                Description = request.Description ?? $"Delivery for Job Order {voucherNo} (SO {jo.SaleOrderVNo})",
                Narration = request.Narration,
                CashReceipt = request.CashReceipt,
                CashBack = request.CashBack,
                JobOrderVNo = voucherNo,
                Payments = request.Payments,
                Lines = request.Lines
            }, cancellationToken);
        }

        string customerId = !string.IsNullOrWhiteSpace(request.CustomerAccountId)
            ? request.CustomerAccountId
            : jo.CustomerAccountId ?? throw new ConflictException("Customer account is required to create a Sale.");

        var saleLines = new List<SaleLineRequest>();
        var deliveredPairs = new List<(string ItemId, decimal Qty)>();
        int seq = 1;

        foreach (var reqLine in request.Lines.Where(l => l.Qty > 0))
        {
            var joItem = jo.Details.FirstOrDefault(d => d.Seq == reqLine.Seq && d.ItemId == reqLine.ItemId)
                ?? jo.Details.FirstOrDefault(d => d.ItemId == reqLine.ItemId)
                ?? throw new ConflictException($"Item {reqLine.ItemId} is not part of Job Order {voucherNo}.");

            decimal remaining = joItem.OrderedQty - joItem.DeliveredQty;
            if (reqLine.Qty > remaining)
                throw new ConflictException($"Requested delivery qty ({reqLine.Qty}) exceeds remaining qty ({remaining}).");

            saleLines.Add(new SaleLineRequest
            {
                Seq = seq++,
                ItemId = joItem.ItemId,
                Qty = reqLine.Qty,
                Rate = reqLine.Rate ?? joItem.SaleRate,
                Discount = reqLine.Discount ?? 0,
                Carriage = reqLine.Carriage
            });

            deliveredPairs.Add((joItem.ItemId, reqLine.Qty));
        }

        if (saleLines.Count == 0)
            throw new ConflictException("Select at least one line with quantity > 0.");

        string saleVNo = await _saleService.CreateAsync(new SaleCreateRequest
        {
            Date = request.Date,
            Account = customerId,
            Description = request.Description ?? $"Delivery for Job Order {voucherNo}",
            Narration = request.Narration,
            CashReceipt = request.CashReceipt,
            CashBack = request.CashBack,
            Payments = request.Payments,
            JobOrderVNo = voucherNo,
            Lines = saleLines
        }, cancellationToken);

        await _syncService.OnJobOrderSaleDeliveredAsync(voucherNo, saleVNo, null, deliveredPairs, cancellationToken);
        return saleVNo;
    }

    private static JobOrderListItemResponse MapListItem(JobOrder jo) => new()
    {
        Id = jo.Id,
        Date = jo.VDate,
        VoucherNo = jo.VNo,
        Title = jo.Title,
        CustomerAccountId = jo.CustomerAccountId,
        CustomerName = jo.CustomerAccount?.Title ?? jo.CustomerAccountId,
        SaleOrderVNo = jo.SaleOrderVNo,
        AssignedToHrId = jo.AssignedToHrId,
        AssignedToName = jo.AssignedTo?.Name,
        Priority = jo.Priority,
        StartDate = jo.StartDate,
        TargetDeliveryDate = jo.TargetDeliveryDate,
        ActualDeliveryDate = jo.ActualDeliveryDate,
        Status = jo.Status,
        CurrentStage = jo.CurrentStage,
        ProgressPercent = jo.ProgressPercent,
        TotalOrderedQty = jo.Details.Sum(d => d.OrderedQty),
        TotalProcuredQty = jo.Details.Sum(d => d.ProcuredQty),
        TotalReceivedQty = jo.Details.Sum(d => d.ReceivedQty),
        TotalDeliveredQty = jo.Details.Sum(d => d.DeliveredQty),
        EstimatedRevenue = jo.Details.Sum(d => d.OrderedQty * d.SaleRate),
        EstimatedCost = jo.Details.Sum(d => d.OrderedQty * d.EstimatedCostRate),
        TotalExpenses = jo.Expenses.Sum(e => e.Amount),
        ApprovedBy = jo.ApprovedBy,
        ApprovedOn = jo.ApprovedOn,
        CreatedBy = jo.CreatedBy,
        CreatedOn = jo.CreatedOn
    };

    private async Task<string> GenerateNextVoucherNoAsync(CancellationToken cancellationToken)
    {
        var existing = await _jobOrderRepo.GetAll()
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
