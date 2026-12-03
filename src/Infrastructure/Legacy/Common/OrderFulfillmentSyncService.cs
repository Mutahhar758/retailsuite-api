using Microsoft.EntityFrameworkCore;
using Retailer.Application.Common.Interfaces;
using Retailer.Application.Common.Persistence;
using Retailer.Application.Legacy.Common;
using Retailer.Domain.Common.Enums;
using Retailer.Domain.Legacy;
using Retailer.Shared.Common;

namespace Retailer.Infrastructure.Legacy.Common;

internal class OrderFulfillmentSyncService : IOrderFulfillmentSyncService
{
    private readonly IRepository<SaleOrderMaster> _saleOrderMasterRepository;
    private readonly IRepository<SaleOrderDetail> _saleOrderDetailRepository;
    private readonly IRepository<PurchaseOrderMaster> _purchaseOrderMasterRepository;
    private readonly IRepository<PurchaseOrderDetail> _purchaseOrderDetailRepository;
    private readonly IRepository<JobOrder> _jobOrderRepository;
    private readonly IRepository<JobOrderItem> _jobOrderItemRepository;
    private readonly IRepository<JobOrderProgressLog> _jobOrderProgressLogRepository;
    private readonly ICurrentUser _currentUser;

    public OrderFulfillmentSyncService(
        IRepository<SaleOrderMaster> saleOrderMasterRepository,
        IRepository<SaleOrderDetail> saleOrderDetailRepository,
        IRepository<PurchaseOrderMaster> purchaseOrderMasterRepository,
        IRepository<PurchaseOrderDetail> purchaseOrderDetailRepository,
        IRepository<JobOrder> jobOrderRepository,
        IRepository<JobOrderItem> jobOrderItemRepository,
        IRepository<JobOrderProgressLog> jobOrderProgressLogRepository,
        ICurrentUser currentUser)
    {
        _saleOrderMasterRepository = saleOrderMasterRepository;
        _saleOrderDetailRepository = saleOrderDetailRepository;
        _purchaseOrderMasterRepository = purchaseOrderMasterRepository;
        _purchaseOrderDetailRepository = purchaseOrderDetailRepository;
        _jobOrderRepository = jobOrderRepository;
        _jobOrderItemRepository = jobOrderItemRepository;
        _jobOrderProgressLogRepository = jobOrderProgressLogRepository;
        _currentUser = currentUser;
    }

    public async Task OnSaleDeletedAsync(
        string saleVNo,
        string? saleOrderVNo,
        string? jobOrderVNo,
        IReadOnlyList<(string ItemId, decimal Qty)> deletedLines,
        CancellationToken cancellationToken)
    {
        if (deletedLines.Count == 0)
            return;

        var qtyByItem = deletedLines
            .GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));

        // 1. Reverse SaleOrder FulfilledQty
        if (!string.IsNullOrWhiteSpace(saleOrderVNo))
        {
            var soMaster = await _saleOrderMasterRepository.GetAll()
                .Include(x => x.Details)
                .FirstOrDefaultAsync(x => x.VType == "SO" && x.VNo == saleOrderVNo, cancellationToken);

            if (soMaster is not null)
            {
                foreach (var kvp in qtyByItem)
                {
                    decimal remainingToReverse = kvp.Value;
                    foreach (var line in soMaster.Details.Where(d => d.ItemId == kvp.Key && d.FulfilledQty > 0).OrderByDescending(d => d.Seq))
                    {
                        decimal deduct = Math.Min(line.FulfilledQty, remainingToReverse);
                        line.FulfilledQty -= deduct;
                        remainingToReverse -= deduct;
                        if (remainingToReverse <= 0) break;
                    }
                }

                decimal totalOrdered = soMaster.Details.Sum(d => d.Qty);
                decimal totalFulfilled = soMaster.Details.Sum(d => d.FulfilledQty);
                if (soMaster.Status != OrderStatus.Cancelled && soMaster.Status != OrderStatus.Closed)
                {
                    soMaster.Status = totalFulfilled <= 0
                        ? OrderStatus.Approved
                        : (totalFulfilled >= totalOrdered ? OrderStatus.Completed : OrderStatus.PartiallyFulfilled);
                }

                await _saleOrderMasterRepository.UpdateAsync(soMaster, false);
            }
        }

        // 2. Reverse JobOrder DeliveredQty
        var targetJobOrderVNo = jobOrderVNo;
        if (string.IsNullOrWhiteSpace(targetJobOrderVNo) && !string.IsNullOrWhiteSpace(saleOrderVNo))
        {
            targetJobOrderVNo = await _jobOrderRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.SaleOrderVNo == saleOrderVNo && x.Status != JobOrderStatus.Cancelled)
                .Select(x => x.VNo)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(targetJobOrderVNo))
        {
            var jo = await _jobOrderRepository.GetAll()
                .Include(x => x.Details)
                .FirstOrDefaultAsync(x => x.VType == "JO" && x.VNo == targetJobOrderVNo, cancellationToken);

            if (jo is not null)
            {
                foreach (var kvp in qtyByItem)
                {
                    decimal remainingToReverse = kvp.Value;
                    foreach (var item in jo.Details.Where(d => d.ItemId == kvp.Key && d.DeliveredQty > 0).OrderByDescending(d => d.Seq))
                    {
                        decimal deduct = Math.Min(item.DeliveredQty, remainingToReverse);
                        item.DeliveredQty -= deduct;
                        remainingToReverse -= deduct;
                        if (remainingToReverse <= 0) break;
                    }
                }

                RecalculateJobOrderProgress(jo, isDeliveryEvent: true);
                await _jobOrderRepository.UpdateAsync(jo, false);

                await _jobOrderProgressLogRepository.AddAsync(new JobOrderProgressLog
                {
                    JobOrderId = jo.Id,
                    LogDate = PakistanTime.Now,
                    Stage = jo.CurrentStage,
                    ProgressPercent = jo.ProgressPercent,
                    EventType = "SaleReversed",
                    LinkedVType = "SL",
                    LinkedVNo = saleVNo,
                    Remarks = $"Sale {saleVNo} was deleted; delivered quantities reversed.",
                    LoggedBy = GetActorName()
                }, false);
            }
        }

        await _jobOrderRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task OnPurchaseDeletedAsync(
        string purchaseVNo,
        string? purchaseOrderVNo,
        string? jobOrderVNo,
        IReadOnlyList<(string ItemId, decimal Qty)> deletedLines,
        CancellationToken cancellationToken)
    {
        if (deletedLines.Count == 0)
            return;

        var qtyByItem = deletedLines
            .GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));

        string? resolvedJobOrderVNo = jobOrderVNo;

        // 1. Reverse PurchaseOrder ReceivedQty
        if (!string.IsNullOrWhiteSpace(purchaseOrderVNo))
        {
            var poMaster = await _purchaseOrderMasterRepository.GetAll()
                .Include(x => x.Details)
                .FirstOrDefaultAsync(x => x.VType == "PO" && x.VNo == purchaseOrderVNo, cancellationToken);

            if (poMaster is not null)
            {
                resolvedJobOrderVNo ??= poMaster.JobOrderVNo;

                foreach (var kvp in qtyByItem)
                {
                    decimal remainingToReverse = kvp.Value;
                    foreach (var line in poMaster.Details.Where(d => d.ItemId == kvp.Key && d.ReceivedQty > 0).OrderByDescending(d => d.Seq))
                    {
                        decimal deduct = Math.Min(line.ReceivedQty, remainingToReverse);
                        line.ReceivedQty -= deduct;
                        remainingToReverse -= deduct;
                        if (remainingToReverse <= 0) break;
                    }
                }

                decimal totalOrdered = poMaster.Details.Sum(d => d.Qty);
                decimal totalReceived = poMaster.Details.Sum(d => d.ReceivedQty);
                if (poMaster.Status != OrderStatus.Cancelled && poMaster.Status != OrderStatus.Closed)
                {
                    poMaster.Status = totalReceived <= 0
                        ? OrderStatus.Approved
                        : (totalReceived >= totalOrdered ? OrderStatus.Completed : OrderStatus.PartiallyFulfilled);
                }

                await _purchaseOrderMasterRepository.UpdateAsync(poMaster, false);
            }
        }

        // 2. Reverse JobOrder ReceivedQty
        if (!string.IsNullOrWhiteSpace(resolvedJobOrderVNo))
        {
            var jo = await _jobOrderRepository.GetAll()
                .Include(x => x.Details)
                .FirstOrDefaultAsync(x => x.VType == "JO" && x.VNo == resolvedJobOrderVNo, cancellationToken);

            if (jo is not null)
            {
                foreach (var kvp in qtyByItem)
                {
                    decimal remainingToReverse = kvp.Value;
                    foreach (var item in jo.Details.Where(d => d.ItemId == kvp.Key && d.ReceivedQty > 0).OrderByDescending(d => d.Seq))
                    {
                        decimal deduct = Math.Min(item.ReceivedQty, remainingToReverse);
                        item.ReceivedQty -= deduct;
                        remainingToReverse -= deduct;
                        if (remainingToReverse <= 0) break;
                    }
                }

                RecalculateJobOrderProgress(jo, isDeliveryEvent: false);
                await _jobOrderRepository.UpdateAsync(jo, false);

                await _jobOrderProgressLogRepository.AddAsync(new JobOrderProgressLog
                {
                    JobOrderId = jo.Id,
                    LogDate = PakistanTime.Now,
                    Stage = jo.CurrentStage,
                    ProgressPercent = jo.ProgressPercent,
                    EventType = "PurchaseReversed",
                    LinkedVType = "PU",
                    LinkedVNo = purchaseVNo,
                    Remarks = $"Purchase {purchaseVNo} was deleted; received quantities reversed.",
                    LoggedBy = GetActorName()
                }, false);
            }
        }

        await _jobOrderRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task OnJobOrderPurchaseReceivedAsync(
        string jobOrderVNo,
        string purchaseVNo,
        string? purchaseOrderVNo,
        IReadOnlyList<(string ItemId, decimal Qty)> receivedLines,
        CancellationToken cancellationToken)
    {
        var jo = await _jobOrderRepository.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == "JO" && x.VNo == jobOrderVNo, cancellationToken);

        if (jo is null) return;

        var qtyByItem = receivedLines
            .GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));

        foreach (var kvp in qtyByItem)
        {
            decimal remaining = kvp.Value;
            foreach (var item in jo.Details.Where(d => d.ItemId == kvp.Key).OrderBy(d => d.Seq))
            {
                decimal headroom = Math.Max(0, item.OrderedQty - item.ReceivedQty);
                decimal add = headroom > 0 ? Math.Min(headroom, remaining) : remaining;
                item.ReceivedQty += add;
                remaining -= add;
                if (remaining <= 0) break;
            }
        }

        if (jo.Status == JobOrderStatus.Approved || jo.Status == JobOrderStatus.Draft)
        {
            jo.Status = JobOrderStatus.InProgress;
        }

        decimal totalOrdered = jo.Details.Sum(d => d.OrderedQty);
        decimal totalReceived = jo.Details.Sum(d => d.ReceivedQty);
        if (totalOrdered > 0 && totalReceived >= totalOrdered &&
            (jo.CurrentStage == "Order Confirmed" || jo.CurrentStage == "Procurement / PO Raised"))
        {
            jo.CurrentStage = "Goods Received";
        }

        RecalculateJobOrderProgress(jo, isDeliveryEvent: false);
        await _jobOrderRepository.UpdateAsync(jo, false);

        var totalQtyReceived = receivedLines.Sum(x => x.Qty);
        await _jobOrderProgressLogRepository.AddAsync(new JobOrderProgressLog
        {
            JobOrderId = jo.Id,
            LogDate = PakistanTime.Now,
            Stage = jo.CurrentStage,
            ProgressPercent = jo.ProgressPercent,
            EventType = "PurchaseReceived",
            LinkedVType = "PU",
            LinkedVNo = purchaseVNo,
            Remarks = $"Received {totalQtyReceived:G29} units via Purchase {purchaseVNo}" +
                      (!string.IsNullOrWhiteSpace(purchaseOrderVNo) ? $" (from PO {purchaseOrderVNo})." : "."),
            LoggedBy = GetActorName()
        }, false);

        await _jobOrderRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task OnJobOrderSaleDeliveredAsync(
        string jobOrderVNo,
        string saleVNo,
        string? saleOrderVNo,
        IReadOnlyList<(string ItemId, decimal Qty)> deliveredLines,
        CancellationToken cancellationToken)
    {
        var jo = await _jobOrderRepository.GetAll()
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.VType == "JO" && x.VNo == jobOrderVNo, cancellationToken);

        if (jo is null) return;

        var qtyByItem = deliveredLines
            .GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Qty));

        foreach (var kvp in qtyByItem)
        {
            decimal remaining = kvp.Value;
            foreach (var item in jo.Details.Where(d => d.ItemId == kvp.Key).OrderBy(d => d.Seq))
            {
                decimal headroom = Math.Max(0, item.OrderedQty - item.DeliveredQty);
                decimal add = headroom > 0 ? Math.Min(headroom, remaining) : remaining;
                item.DeliveredQty += add;
                remaining -= add;
                if (remaining <= 0) break;
            }
        }

        RecalculateJobOrderProgress(jo, isDeliveryEvent: true);
        await _jobOrderRepository.UpdateAsync(jo, false);

        var totalQtyDelivered = deliveredLines.Sum(x => x.Qty);
        await _jobOrderProgressLogRepository.AddAsync(new JobOrderProgressLog
        {
            JobOrderId = jo.Id,
            LogDate = PakistanTime.Now,
            Stage = jo.CurrentStage,
            ProgressPercent = jo.ProgressPercent,
            EventType = "SaleDelivered",
            LinkedVType = "SL",
            LinkedVNo = saleVNo,
            Remarks = $"Delivered {totalQtyDelivered:G29} units via Sale {saleVNo}" +
                      (!string.IsNullOrWhiteSpace(saleOrderVNo) ? $" (SO {saleOrderVNo})." : "."),
            LoggedBy = GetActorName()
        }, false);

        await _jobOrderRepository.SaveChangesAsync(cancellationToken);
    }

    private static void RecalculateJobOrderProgress(JobOrder jo, bool isDeliveryEvent)
    {
        decimal totalOrdered = jo.Details.Sum(d => d.OrderedQty);
        if (totalOrdered <= 0) return;

        decimal totalDelivered = jo.Details.Sum(d => d.DeliveredQty);
        decimal totalReceived = jo.Details.Sum(d => d.ReceivedQty);

        if (totalDelivered >= totalOrdered)
        {
            jo.ProgressPercent = 100;
            jo.CurrentStage = "Delivered";
            jo.Status = JobOrderStatus.Completed;
            jo.ActualDeliveryDate ??= PakistanTime.Today;
        }
        else
        {
            if (jo.Status == JobOrderStatus.Completed)
            {
                jo.Status = JobOrderStatus.InProgress;
                jo.ActualDeliveryDate = null;
            }
            else if (isDeliveryEvent && jo.Status == JobOrderStatus.Approved)
            {
                jo.Status = JobOrderStatus.InProgress;
            }

            // Weighted progress: up to 40% from goods received, 60% from goods delivered
            decimal receiveRatio = Math.Min(1m, totalReceived / totalOrdered);
            decimal deliverRatio = Math.Min(1m, totalDelivered / totalOrdered);
            int computed = (int)Math.Round((receiveRatio * 40m) + (deliverRatio * 60m));
            jo.ProgressPercent = Math.Clamp(computed, 0, 99);
        }
    }

    private string GetActorName() =>
        _currentUser.Username ?? _currentUser.Name ?? _currentUser.GetUserEmail() ?? "System";
}
