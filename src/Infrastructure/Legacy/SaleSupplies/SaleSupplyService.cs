using Microsoft.EntityFrameworkCore;
using Retailer.Shared.Common;
using Retailer.Application.Common.Exceptions;
using Retailer.Application.Common.Interfaces;
using Retailer.Application.Common.Models;
using Retailer.Application.Common.Persistence;
using Retailer.Application.Legacy.Inventory;
using Retailer.Application.Legacy.SaleSupplies;
using Retailer.Domain.Legacy;
using Retailer.Shared.Common.Constants;

namespace Retailer.Infrastructure.Legacy.SaleSupplies;

internal class SaleSupplyService : ISaleSupplyService
{
    private const string VType = "SP";

    private readonly IRepository<SaleSupplyMaster> _saleSupplyMasterRepository;
    private readonly IRepository<SaleSupplyDetail> _saleSupplyDetailRepository;
    private readonly IRepository<GlEntry> _glRepository;
    private readonly IRepository<ItemTransaction> _itemTransactionRepository;
    private readonly IRepository<DefaultAccount> _defaultAccountRepository;
    private readonly IRepository<ItemDetail> _itemRepository;
    private readonly IItemTransactionBalanceService _balanceService;
    private readonly ICurrentTenant _currentTenant;
    private readonly IRepository<VoucherAttachment> _voucherAttachmentRepository;
    private readonly IMediaServiceClient _mediaServiceClient;
    private readonly IRepository<CustomerDetail> _customerDetailRepository;
    private readonly IRepository<ChartOfAccount> _chartOfAccountRepository;

    public SaleSupplyService(
        IRepository<SaleSupplyMaster> saleSupplyMasterRepository,
        IRepository<SaleSupplyDetail> saleSupplyDetailRepository,
        IRepository<GlEntry> glRepository,
        IRepository<ItemTransaction> itemTransactionRepository,
        IRepository<DefaultAccount> defaultAccountRepository,
        IRepository<ItemDetail> itemRepository,
        IItemTransactionBalanceService balanceService,
        ICurrentTenant currentTenant,
        IRepository<VoucherAttachment> voucherAttachmentRepository,
        IMediaServiceClient mediaServiceClient,
        IRepository<CustomerDetail> customerDetailRepository,
        IRepository<ChartOfAccount> chartOfAccountRepository)
    {
        _customerDetailRepository = customerDetailRepository;
        _chartOfAccountRepository = chartOfAccountRepository;
        _saleSupplyMasterRepository = saleSupplyMasterRepository;
        _saleSupplyDetailRepository = saleSupplyDetailRepository;
        _glRepository = glRepository;
        _itemTransactionRepository = itemTransactionRepository;
        _defaultAccountRepository = defaultAccountRepository;
        _itemRepository = itemRepository;
        _balanceService = balanceService;
        _currentTenant = currentTenant;
        _voucherAttachmentRepository = voucherAttachmentRepository;
        _mediaServiceClient = mediaServiceClient;
    }

    public async Task<List<SaleSupplyResponse>> GetListAsync(SaleSupplyListFilter filter, CancellationToken cancellationToken)
    {
        var query = _saleSupplyMasterRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VType == VType);

        if (filter.FromDate.HasValue)
            query = query.Where(x => x.VDate >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(x => x.VDate <= filter.ToDate.Value);

        if (!string.IsNullOrWhiteSpace(filter.ItemId))
            query = query.Where(x => x.ItemId == filter.ItemId);

        if (!string.IsNullOrWhiteSpace(filter.VoucherNo))
            query = query.Where(x => x.VNo == filter.VoucherNo);

        return await query
            .Select(x => new SaleSupplyResponse
            {
                Date = x.VDate,
                VoucherNo = x.VNo,
                Item = x.Item != null ? x.Item.Title : x.ItemId!,
                CreatedBy = x.CreatedBy,
                CreatedOn = x.CreatedOn,
                LastModifiedBy = x.LastModifiedBy,
                LastModifiedOn = x.LastModifiedOn,
                SupplyOrderMasterId = x.SupplyOrderMasterId,
                SupplyOrderTitle = x.SupplyOrderMaster != null ? x.SupplyOrderMaster.Title : null
            })
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.VoucherNo)
            .ToListAsync(cancellationToken);
    }

    public async Task<PaginationResponse<SaleSupplyResponse>> GetPagedListAsync(SaleSupplyPagedListFilter filter, CancellationToken cancellationToken)
    {
        var query = _saleSupplyMasterRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.VType == VType);

        if (filter.FromDate.HasValue)
            query = query.Where(x => x.VDate >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(x => x.VDate <= filter.ToDate.Value);

        if (!string.IsNullOrWhiteSpace(filter.ItemId))
            query = query.Where(x => x.ItemId == filter.ItemId);

        if (!string.IsNullOrWhiteSpace(filter.VoucherNo))
            query = query.Where(x => x.VNo == filter.VoucherNo);

        var projected = query
            .Select(x => new SaleSupplyResponse
            {
                Date = x.VDate,
                VoucherNo = x.VNo,
                Item = x.Item != null ? x.Item.Title : x.ItemId!,
                CreatedBy = x.CreatedBy,
                CreatedOn = x.CreatedOn,
                LastModifiedBy = x.LastModifiedBy,
                LastModifiedOn = x.LastModifiedOn,
                SupplyOrderMasterId = x.SupplyOrderMasterId,
                SupplyOrderTitle = x.SupplyOrderMaster != null ? x.SupplyOrderMaster.Title : null
            });

        var pageNumber = filter.PageNumber <= 0 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize <= 0
            ? SaleSupplyPagedListFilter.DefaultPageSize
            : Math.Min(filter.PageSize, SaleSupplyPagedListFilter.MaxPageSize);

        var totalCount = await projected.CountAsync(cancellationToken);

        var items = await projected
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.VoucherNo)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginationResponse<SaleSupplyResponse>(items, totalCount, pageNumber, pageSize);
    }
    public async Task<List<SaleSupplyLineResponse>> GetDetailAsync(string voucherNo, CancellationToken cancellationToken)
    {
        return await (
            from d in _saleSupplyDetailRepository.GetAll().AsNoTracking()
            join m in _saleSupplyMasterRepository.GetAll().AsNoTracking()
                on new { d.VType, d.VNo } equals new { m.VType, VNo = m.VNo }
            where d.VType == VType && d.VNo == voucherNo
             orderby d.Seq
            select new SaleSupplyLineResponse
            {
                Seq = d.Seq,
                Date = m.VDate,
                VoucherNo = d.VNo,
                ItemId = m.ItemId!,
                ItemTitle = m.Item != null ? m.Item.Title : m.ItemId,
                Narration = m.Narration != null ? m.Narration.Title : m.NarrationId,
                NarrationId = m.NarrationId,
                Description = m.Descr,
                SupplyOrderMasterId = m.SupplyOrderMasterId,
                CustomerId = d.CustomerAccountId!,
                CustomerTitle = d.CustomerAccount != null ? d.CustomerAccount.Title : d.CustomerAccountId,
                Unit = d.UnitId,
                Qty = d.Qty,
                Rate = d.GrossRate,
                Discount = d.Discount,
                AddLess = d.AddLess,
                Carriage = d.Carriage,
                Amount = d.Amount,
                SecUnit = d.SecUnitId,
                SecQty = d.SecQty,
                SecRate = d.SecRate,
                QtyInPack = d.QtyInPack,
                Packing = d.Packing,
                CreatedBy = m.CreatedBy,
                CreatedOn = m.CreatedOn,
                LastModifiedBy = m.LastModifiedBy,
                LastModifiedOn = m.LastModifiedOn
            }).ToListAsync(cancellationToken);
    }

    public async Task<string> CreateAsync(SaleSupplyCreateRequest request, CancellationToken cancellationToken)
    {
        var maxVoucherNo = await _saleSupplyMasterRepository.GetAll()
            .IgnoreQueryFilters([GlobalQueryFilterConstants.SoftDelete])
            .AsNoTracking()
            .Where(x => x.VType == VType)
            .MaxAsync(x => (string?)x.VNo, cancellationToken);

        var nextNum = maxVoucherNo == null ? 1L : long.Parse(maxVoucherNo) + 1;
        var voucherNo = nextNum.ToString("D5");

        var isWanda = _currentTenant.HasVariablePackFeature;
        var grossAmount = request.Lines.Sum(x => isWanda
            ? (x.Qty * x.Rate)
            : ((x.Qty * x.Rate) + ((x.SecQty ?? 0) * (x.SecRate ?? 0))));
        var discountAmount = request.Lines.Sum(x => x.Discount);
        var netAmount = request.Lines.Sum(x => isWanda
            ? ((x.Qty * x.Rate) - x.Discount) + ((x.SecQty ?? 0) * (x.Carriage ?? 0)) + x.AddLess
            : (((x.Qty * x.Rate) + ((x.SecQty ?? 0) * (x.SecRate ?? 0))) - x.Discount) + (x.Carriage ?? 0) + x.AddLess);

        var master = new SaleSupplyMaster
        {
            VDate = request.Date,
            VTime = PakistanTime.CurrentTime,
            VType = VType,
            VNo = voucherNo,
            ItemId = request.ItemId,
            Descr = request.Description,
            NarrationId = request.Narration,
            SupplyOrderMasterId = request.SupplyOrderMasterId,
            Amount = grossAmount,
            Discount = discountAmount,
            NetAmount = netAmount,
            Counter = "001"
        };

        await _saleSupplyMasterRepository.AddAsync(master, false);

        var item = !string.IsNullOrWhiteSpace(request.ItemId)
            ? await _itemRepository.GetAll().AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.ItemId, cancellationToken)
            : null;

        foreach (var line in request.Lines)
        {
            var resolvedUnitId = item?.DefaultUnitId ?? item?.PrimaryUnitId;
            var resolvedSecUnitId = item?.SecondaryUnitId;

            var lineAmount = isWanda
                ? ((line.Qty * line.Rate) - line.Discount) + ((line.SecQty ?? 0) * (line.Carriage ?? 0)) + line.AddLess
                : (((line.Qty * line.Rate) + ((line.SecQty ?? 0) * (line.SecRate ?? 0))) - line.Discount) + (line.Carriage ?? 0) + line.AddLess;

            await _saleSupplyDetailRepository.AddAsync(new SaleSupplyDetail
            {
                VType = VType,
                VNo = voucherNo,
                Seq = line.Seq,
                CustomerAccountId = line.CustomerId,
                UnitId = resolvedUnitId,
                Qty = line.Qty,
                GrossRate = line.Rate,
                Discount = line.Discount,
                AddLess = line.AddLess,
                Carriage = line.Carriage ?? 0m,
                Amount = lineAmount,
                SecUnitId = resolvedSecUnitId,
                SecQty = line.SecQty,
                SecRate = line.SecRate,
                QtyInPack = line.QtyInPack,
                Packing = line.Packing
            }, false);
        }

        await UpsertItemTransactionsAsync(voucherNo, request.Date, request.ItemId, request.Lines, "001", item, cancellationToken);
        await UpsertGlEntriesAsync(voucherNo, request.Date, request.Narration, request.Description, request.Lines, cancellationToken);

        if (request.AttachmentMediaIds?.Count > 0)
        {
            var existingMediaIds = await _voucherAttachmentRepository.GetAll()
                .Where(x => x.VType == VType && x.VNo == voucherNo)
                .Select(x => x.MediaId)
                .ToListAsync(cancellationToken);

            foreach (var mediaId in request.AttachmentMediaIds.Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().Except(existingMediaIds))
            {
                await _voucherAttachmentRepository.AddAsync(new VoucherAttachment
                {
                    VType = VType,
                    VNo = voucherNo,
                    MediaId = mediaId
                }, false);
            }
        }

        await _saleSupplyMasterRepository.SaveChangesAsync(cancellationToken);
        return voucherNo;
    }

    public async Task UpdateAsync(string voucherNo, SaleSupplyUpdateRequest request, CancellationToken cancellationToken)
    {
        var master = await _saleSupplyMasterRepository.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken);

        if (master is null)
            throw new NotFoundException($"Sale supply voucher '{voucherNo}' not found.");

        var isWanda = _currentTenant.HasVariablePackFeature;
        var grossAmount = request.Lines.Sum(x => isWanda
            ? (x.Qty * x.Rate)
            : ((x.Qty * x.Rate) + ((x.SecQty ?? 0) * (x.SecRate ?? 0))));
        var discountAmount = request.Lines.Sum(x => x.Discount);
        var netAmount = request.Lines.Sum(x => isWanda
            ? ((x.Qty * x.Rate) - x.Discount) + ((x.SecQty ?? 0) * (x.Carriage ?? 0)) + x.AddLess
            : (((x.Qty * x.Rate) + ((x.SecQty ?? 0) * (x.SecRate ?? 0))) - x.Discount) + (x.Carriage ?? 0) + x.AddLess);

        master.VDate = request.Date;
        master.VTime = PakistanTime.CurrentTime;
        master.ItemId = request.ItemId;
        master.Descr = request.Description;
        master.NarrationId = request.Narration;
        master.SupplyOrderMasterId = request.SupplyOrderMasterId;
        master.Amount = grossAmount;
        master.Discount = discountAmount;
        master.NetAmount = netAmount;

        await _saleSupplyMasterRepository.UpdateAsync(master, false);

        var item = !string.IsNullOrWhiteSpace(request.ItemId)
            ? await _itemRepository.GetAll().AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.ItemId, cancellationToken)
            : null;

        var existingDetailMap = await _saleSupplyDetailRepository.GetAll()
            .Where(x => x.VType == VType && x.VNo == voucherNo)
            .ToDictionaryAsync(x => x.Seq, cancellationToken);

        foreach (var line in request.Lines)
        {
            var resolvedUnitId = item?.DefaultUnitId ?? item?.PrimaryUnitId;
            var resolvedSecUnitId = item?.SecondaryUnitId;

            existingDetailMap.TryGetValue(line.Seq, out var existing);

            var lineAmount = isWanda
                ? ((line.Qty * line.Rate) - line.Discount) + ((line.SecQty ?? 0) * (line.Carriage ?? 0)) + line.AddLess
                : (((line.Qty * line.Rate) + ((line.SecQty ?? 0) * (line.SecRate ?? 0))) - line.Discount) + (line.Carriage ?? 0) + line.AddLess;

            if (existing is null)
            {
                await _saleSupplyDetailRepository.AddAsync(new SaleSupplyDetail
                {
                    VType = VType,
                    VNo = voucherNo,
                    Seq = line.Seq,
                    CustomerAccountId = line.CustomerId,
                    UnitId = resolvedUnitId,
                    Qty = line.Qty,
                    GrossRate = line.Rate,
                    Discount = line.Discount,
                    AddLess = line.AddLess,
                    Carriage = line.Carriage ?? 0m,
                    Amount = lineAmount,
                    SecUnitId = resolvedSecUnitId,
                    SecQty = line.SecQty,
                    SecRate = line.SecRate,
                    QtyInPack = line.QtyInPack,
                    Packing = line.Packing
                }, false);
            }
            else
            {
                existing.CustomerAccountId = line.CustomerId;
                existing.UnitId = resolvedUnitId;
                existing.Qty = line.Qty;
                existing.GrossRate = line.Rate;
                existing.Discount = line.Discount;
                existing.AddLess = line.AddLess;
                existing.Carriage = line.Carriage ?? 0m;
                existing.Amount = lineAmount;
                existing.SecUnitId = resolvedSecUnitId;
                existing.SecQty = line.SecQty;
                existing.SecRate = line.SecRate;
                existing.QtyInPack = line.QtyInPack;
                existing.Packing = line.Packing;

                await _saleSupplyDetailRepository.UpdateAsync(existing, false);
            }
        }

        var lineSeqSet = request.Lines.Select(x => x.Seq).ToHashSet();
        var staleDetails = existingDetailMap.Values.Where(x => !lineSeqSet.Contains(x.Seq)).ToList();

        if (staleDetails.Count > 0)
            await _saleSupplyDetailRepository.DeleteRangeAsync(staleDetails, false);

        await UpsertItemTransactionsAsync(voucherNo, request.Date, request.ItemId, request.Lines, master.Counter, item, cancellationToken);
        await UpsertGlEntriesAsync(voucherNo, request.Date, request.Narration, request.Description, request.Lines, cancellationToken);

        if (request.AttachmentMediaIds?.Count > 0)
        {
            var existingMediaIds = await _voucherAttachmentRepository.GetAll()
                .Where(x => x.VType == VType && x.VNo == voucherNo)
                .Select(x => x.MediaId)
                .ToListAsync(cancellationToken);

            foreach (var mediaId in request.AttachmentMediaIds.Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().Except(existingMediaIds))
            {
                await _voucherAttachmentRepository.AddAsync(new VoucherAttachment
                {
                    VType = VType,
                    VNo = voucherNo,
                    MediaId = mediaId
                }, false);
            }
        }

        await _saleSupplyMasterRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(string voucherNo, CancellationToken cancellationToken)
    {
        var details = await _saleSupplyDetailRepository.GetAll()
            .Where(x => x.VType == VType && x.VNo == voucherNo)
            .ToListAsync(cancellationToken);

        var masters = await _saleSupplyMasterRepository.GetAll()
            .Where(x => x.VType == VType && x.VNo == voucherNo)
            .ToListAsync(cancellationToken);

        var glEntries = await _glRepository.GetAll()
            .Where(x => x.VType == VType && x.VoucherNo == voucherNo)
            .ToListAsync(cancellationToken);

        var itemTransactions = await _itemTransactionRepository.GetAll()
            .Where(x => x.VType == VType && x.VNo == voucherNo)
            .ToListAsync(cancellationToken);

        await _saleSupplyDetailRepository.DeleteRangeAsync(details, true);
        await _saleSupplyMasterRepository.DeleteRangeAsync(masters, true);
        await _glRepository.DeleteRangeAsync(glEntries, true);
        await _itemTransactionRepository.DeleteRangeAsync(itemTransactions, true);
    }

    public async Task DeleteLineAsync(string voucherNo, int seq, CancellationToken cancellationToken)
    {
        var line = await _saleSupplyDetailRepository.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo && x.Seq == seq, cancellationToken);

        if (line is not null)
            await _saleSupplyDetailRepository.DeleteAsync(line, false);

        var itemTransaction = await _itemTransactionRepository.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo && x.Seq == seq, cancellationToken);

        if (itemTransaction is not null)
            await _itemTransactionRepository.DeleteAsync(itemTransaction, false);

        var isWanda = _currentTenant.HasVariablePackFeature;
        var totals = await _saleSupplyDetailRepository.GetAll()
            .Where(x => x.VType == VType && x.VNo == voucherNo)
            .GroupBy(x => 1)
            .Select(g => new
            {
                Amount = g.Sum(x => (decimal?)((x.Qty * x.GrossRate) + (isWanda ? 0 : ((x.SecQty ?? 0) * (x.SecRate ?? 0))))) ?? 0,
                Discount = g.Sum(x => (decimal?)x.Discount) ?? 0,
                NetAmount = g.Sum(x => (decimal?)x.Amount) ?? 0
            })
            .FirstOrDefaultAsync(cancellationToken);

        var master = await _saleSupplyMasterRepository.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken);

        if (master is not null)
        {
            master.Amount = totals?.Amount ?? 0;
            master.Discount = totals?.Discount ?? 0;
            master.NetAmount = totals?.NetAmount ?? 0;
            await _saleSupplyMasterRepository.UpdateAsync(master, false);
        }

        var gl = await _glRepository.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VoucherNo == voucherNo && x.VSeq == seq, cancellationToken);

        if (gl is not null)
            await _glRepository.DeleteAsync(gl, false);

        await _saleSupplyMasterRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task UpsertGlEntriesAsync(
        string voucherNo,
        DateOnly date,
        string? narration,
        string? description,
        List<SaleSupplyLineRequest> lines,
        CancellationToken cancellationToken)
    {
        var saleSupplyAccount = await _defaultAccountRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.Title == VType)
            .Select(x => x.AccountId)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(saleSupplyAccount))
            throw new NotFoundException("Default sale supply account is not configured.");

        var isWanda = _currentTenant.HasVariablePackFeature;
        var existingGlMap = await _glRepository.GetAll()
            .Where(x => x.VType == VType && x.VoucherNo == voucherNo)
            .ToDictionaryAsync(x => x.VSeq, cancellationToken);

        var customerIds = lines
            .Select(x => x.CustomerId)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct()
            .ToList();

        var parentMap = customerIds.Count > 0
            ? await _customerDetailRepository.GetAll()
                .AsNoTracking()
                .Where(x => customerIds.Contains(x.Id) && !string.IsNullOrWhiteSpace(x.ParentCustomerAccountId))
                .Select(x => new { x.Id, x.ParentCustomerAccountId })
                .ToDictionaryAsync(x => x.Id, x => x.ParentCustomerAccountId!, cancellationToken)
            : new Dictionary<string, string>();

        var subAccountIds = parentMap.Keys.ToList();
        var subTitleMap = subAccountIds.Count > 0
            ? await _chartOfAccountRepository.GetAll()
                .AsNoTracking()
                .Where(x => subAccountIds.Contains(x.Id))
                .Select(x => new { x.Id, x.Title })
                .ToDictionaryAsync(x => x.Id, x => x.Title, cancellationToken)
            : new Dictionary<string, string>();

        foreach (var line in lines)
        {
            var lineCarriage = isWanda ? ((line.SecQty ?? 0) * (line.Carriage ?? 0)) : (line.Carriage ?? 0);
            var amount = ((line.Qty * line.Rate) - line.Discount) + lineCarriage + line.AddLess + (isWanda ? 0 : ((line.SecQty ?? 0) * (line.SecRate ?? 0)));
            existingGlMap.TryGetValue(line.Seq, out var gl);

            if (amount <= 0)
            {
                if (gl is not null)
                    await _glRepository.DeleteAsync(gl, false);

                continue;
            }

            string? parentAccountId = null;
            var isSub = !string.IsNullOrWhiteSpace(line.CustomerId) && parentMap.TryGetValue(line.CustomerId, out parentAccountId);
            var effectiveDrAccount = isSub ? parentAccountId! : line.CustomerId;
            var lineRemarks = description;
            if (isSub)
            {
                var subTitle = subTitleMap.TryGetValue(line.CustomerId, out var title) && !string.IsNullOrWhiteSpace(title)
                    ? title
                    : line.CustomerId;
                var prefix = $"[Sub: {subTitle}]";
                lineRemarks = string.IsNullOrWhiteSpace(description) ? prefix : $"{prefix} {description}";
            }

            if (gl is null)
            {
                await _glRepository.AddAsync(new GlEntry
                {
                    VDate = date,
                    VTime = PakistanTime.CurrentTime,
                    VoucherNo = voucherNo,
                    VType = VType,
                    VSeq = line.Seq,
                    DrAccountId = effectiveDrAccount,
                    CrAccountId = saleSupplyAccount,
                    Amount = amount,
                    NarrationId = narration,
                    Remarks = lineRemarks,
                    Clear = 0
                }, false);
            }
            else
            {
                gl.VDate = date;
                gl.VTime = PakistanTime.CurrentTime;
                gl.DrAccountId = effectiveDrAccount;
                gl.CrAccountId = saleSupplyAccount;
                gl.Amount = amount;
                gl.NarrationId = narration;
                gl.Remarks = lineRemarks;

                await _glRepository.UpdateAsync(gl, false);
            }
        }

        var lineSeqSet = lines.Select(x => x.Seq).ToHashSet();
        var staleEntries = existingGlMap.Values.Where(x => !lineSeqSet.Contains(x.VSeq)).ToList();

        if (staleEntries.Count > 0)
            await _glRepository.DeleteRangeAsync(staleEntries, false);
    }

    private async Task UpsertItemTransactionsAsync(
        string voucherNo,
        DateOnly date,
        string itemId,
        List<SaleSupplyLineRequest> lines,
        string? counter,
        ItemDetail? item,
        CancellationToken cancellationToken)
    {
        var resolvedDefaultUnitId = item?.DefaultUnitId ?? item?.PrimaryUnitId;
        var resolvedDefaultSecUnitId = item?.SecondaryUnitId;

        var isWanda = _currentTenant.HasVariablePackFeature;
        var existingTxMap = await _itemTransactionRepository.GetAll()
            .Where(x => x.VType == VType && x.VNo == voucherNo)
            .ToDictionaryAsync(x => x.Seq, cancellationToken);

        var txsToProcess = new List<ItemTransaction>();
        foreach (var line in lines)
        {
            var resolvedUnitId = resolvedDefaultUnitId;
            var resolvedSecUnitId = resolvedDefaultSecUnitId;

            var lineCarriage = isWanda ? ((line.SecQty ?? 0) * (line.Carriage ?? 0)) : (line.Carriage ?? 0);
            var amount = ((line.Qty * line.Rate) - line.Discount) + lineCarriage + line.AddLess + (isWanda ? 0 : ((line.SecQty ?? 0) * (line.SecRate ?? 0)));
            existingTxMap.TryGetValue(line.Seq, out var tx);

            if (tx is null)
            {
                tx = new ItemTransaction
                {
                    VDate = date,
                    VTime = PakistanTime.CurrentTime,
                    VType = VType,
                    VNo = voucherNo,
                    Seq = line.Seq,
                    TranType = "out",
                    AccountId = line.CustomerId,
                    ItemId = itemId,
                    UnitId = resolvedUnitId,
                    QtyIn = 0,
                    QtyOut = line.Qty,
                    Rate = line.Rate,
                    Amount = amount,
                    Counter = counter,
                    SecUnitId = resolvedSecUnitId,
                    SecQtyIn = 0,
                    SecQtyOut = line.SecQty,
                    SecRate = line.SecRate
                };
                await _itemTransactionRepository.AddAsync(tx, false);
            }
            else
            {
                tx.VDate = date;
                tx.VTime = PakistanTime.CurrentTime;
                tx.TranType = "out";
                tx.AccountId = line.CustomerId;
                tx.ItemId = itemId;
                tx.UnitId = resolvedUnitId;
                tx.QtyIn = 0;
                tx.QtyOut = line.Qty;
                tx.Rate = line.Rate;
                tx.Amount = amount;
                tx.Counter = counter;
                tx.SecUnitId = resolvedSecUnitId;
                tx.SecQtyIn = 0;
                tx.SecQtyOut = line.SecQty;
                tx.SecRate = line.SecRate;

                await _itemTransactionRepository.UpdateAsync(tx, false);
            }

            txsToProcess.Add(tx);
        }

        var lineSeqSet = lines.Select(x => x.Seq).ToHashSet();
        var staleEntries = existingTxMap.Values.Where(x => !lineSeqSet.Contains(x.Seq)).ToList();

        if (staleEntries.Count > 0)
            await _itemTransactionRepository.DeleteRangeAsync(staleEntries, false);

        await _balanceService.ProcessVoucherRunningBalancesAsync(_currentTenant.Id, VType, voucherNo, date, txsToProcess, cancellationToken);
    }

    public async Task<List<SaleSupplyLineResponse>> GetCustomerLinesAsync(
        string customerId,
        DateOnly? fromDate,
        DateOnly? toDate,
        string? itemId,
        CancellationToken cancellationToken)
    {
        var subAccountIds = await _customerDetailRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.ParentCustomerAccountId == customerId)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var targetAccountIds = new HashSet<string>(subAccountIds) { customerId };

        var query = from d in _saleSupplyDetailRepository.GetAll().AsNoTracking()
                    join m in _saleSupplyMasterRepository.GetAll().AsNoTracking()
                        on new { d.VType, d.VNo } equals new { m.VType, VNo = m.VNo }
                    where d.VType == VType && targetAccountIds.Contains(d.CustomerAccountId)
                    select new { d, m };

        if (fromDate.HasValue)
            query = query.Where(x => x.m.VDate >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(x => x.m.VDate <= toDate.Value);

        if (!string.IsNullOrWhiteSpace(itemId))
            query = query.Where(x => x.m.ItemId == itemId);

        var isWanda = _currentTenant.HasVariablePackFeature;

        return await query
            .OrderBy(x => x.m.VDate)
            .ThenBy(x => x.m.VNo)
            .ThenBy(x => x.d.Seq)
            .Select(x => new SaleSupplyLineResponse
            {
                Seq = x.d.Seq,
                Date = x.m.VDate,
                VoucherNo = x.d.VNo,
                ItemId = x.m.ItemId!,
                ItemTitle = x.m.Item != null ? x.m.Item.Title : x.m.ItemId,
                Narration = x.m.Narration != null ? x.m.Narration.Title : x.m.NarrationId,
                NarrationId = x.m.NarrationId,
                Description = x.m.Descr,
                SupplyOrderMasterId = x.m.SupplyOrderMasterId,
                CustomerId = x.d.CustomerAccountId!,
                CustomerTitle = x.d.CustomerAccount != null ? x.d.CustomerAccount.Title : x.d.CustomerAccountId,
                Unit = x.d.UnitId,
                Qty = x.d.Qty,
                Rate = x.d.GrossRate,
                Discount = x.d.Discount,
                AddLess = x.d.AddLess,
                Carriage = x.d.Carriage,
                Amount = x.d.Amount,
                SecUnit = x.d.SecUnitId,
                SecQty = x.d.SecQty,
                SecRate = x.d.SecRate,
                QtyInPack = x.d.QtyInPack,
                Packing = x.d.Packing,
                CreatedBy = x.m.CreatedBy,
                CreatedOn = x.m.CreatedOn,
                LastModifiedBy = x.m.LastModifiedBy,
                LastModifiedOn = x.m.LastModifiedOn
            })
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateLineAsync(string voucherNo, int seq, SaleSupplyLineRequest request, CancellationToken cancellationToken)
    {
        var line = await _saleSupplyDetailRepository.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo && x.Seq == seq, cancellationToken);

        if (line is null)
            throw new NotFoundException($"Sale supply line seq '{seq}' for voucher '{voucherNo}' not found.");

        var master = await _saleSupplyMasterRepository.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo, cancellationToken);

        if (master is null)
            throw new NotFoundException($"Sale supply voucher '{voucherNo}' not found.");

        var item = !string.IsNullOrWhiteSpace(master.ItemId)
            ? await _itemRepository.GetAll().AsNoTracking().FirstOrDefaultAsync(x => x.Id == master.ItemId, cancellationToken)
            : null;

        var resolvedUnitId = item?.DefaultUnitId ?? item?.PrimaryUnitId;
        var resolvedSecUnitId = item?.SecondaryUnitId;

        line.CustomerAccountId = request.CustomerId;
        line.UnitId = resolvedUnitId;
        line.Qty = request.Qty;
        line.GrossRate = request.Rate;
        line.Discount = request.Discount;
        line.AddLess = request.AddLess;
        line.Carriage = request.Carriage ?? 0m;
        line.SecUnitId = resolvedSecUnitId;
        line.SecQty = request.SecQty;
        line.SecRate = request.SecRate;
        line.QtyInPack = request.QtyInPack;
        line.Packing = request.Packing;
        var isWanda = _currentTenant.HasVariablePackFeature;
        var lineAmount = isWanda
            ? ((request.Qty * request.Rate) - request.Discount) + ((request.SecQty ?? 0) * (request.Carriage ?? 0)) + request.AddLess
            : ((request.Qty * request.Rate) - request.Discount) + (request.Carriage ?? 0) + request.AddLess + ((request.SecQty ?? 0) * (request.SecRate ?? 0));
        line.Amount = lineAmount;

        await _saleSupplyDetailRepository.UpdateAsync(line, false);

        var allDetails = await _saleSupplyDetailRepository.GetAll()
            .Where(x => x.VType == VType && x.VNo == voucherNo)
            .ToListAsync(cancellationToken);

        master.Amount = allDetails.Sum(x => (x.Qty * x.GrossRate) + (isWanda ? 0 : ((x.SecQty ?? 0) * (x.SecRate ?? 0))));
        master.Discount = allDetails.Sum(x => x.Discount);
        master.NetAmount = allDetails.Sum(x => ((x.Qty * x.GrossRate) - x.Discount) + (isWanda ? ((x.SecQty ?? 0) * x.Carriage) : x.Carriage) + x.AddLess + (isWanda ? 0 : ((x.SecQty ?? 0) * (x.SecRate ?? 0))));

        await _saleSupplyMasterRepository.UpdateAsync(master, false);

        var netLineAmt = ((request.Qty * request.Rate) - request.Discount) + (isWanda ? ((request.SecQty ?? 0) * (request.Carriage ?? 0)) : (request.Carriage ?? 0)) + request.AddLess + (isWanda ? 0 : ((request.SecQty ?? 0) * (request.SecRate ?? 0)));
        var tx = await _itemTransactionRepository.GetAll()
            .IgnoreQueryFilters([GlobalQueryFilterConstants.SoftDelete])
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo && x.Seq == seq, cancellationToken);

        if (tx is not null)
        {
            tx.DeletedOn = null;
            tx.DeletedBy = null;
            tx.VDate = master.VDate;
            tx.AccountId = request.CustomerId;
            tx.ItemId = master.ItemId!;
            tx.UnitId = resolvedUnitId;
            tx.QtyOut = request.Qty;
            tx.Rate = request.Rate;
            tx.Amount = netLineAmt;
            tx.SecUnitId = resolvedSecUnitId;
            tx.SecQtyOut = request.SecQty;
            tx.SecRate = request.SecRate;

            await _itemTransactionRepository.UpdateAsync(tx, false);
        }

        var saleSupplyAccount = await _defaultAccountRepository.GetAll()
            .AsNoTracking()
            .Where(x => x.Title == VType)
            .Select(x => x.AccountId)
            .FirstOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(saleSupplyAccount))
        {
            var customerDetail = await _customerDetailRepository.GetAll()
                .AsNoTracking()
                .Where(x => x.Id == request.CustomerId)
                .Select(x => new { x.Id, x.ParentCustomerAccountId })
                .FirstOrDefaultAsync(cancellationToken);

            var isSub = !string.IsNullOrWhiteSpace(customerDetail?.ParentCustomerAccountId);
            var effectiveDrAccount = isSub ? customerDetail!.ParentCustomerAccountId! : request.CustomerId;

            var lineRemarks = master.Descr;
            if (isSub)
            {
                var subTitle = await _chartOfAccountRepository.GetAll()
                    .AsNoTracking()
                    .Where(x => x.Id == request.CustomerId)
                    .Select(x => x.Title)
                    .FirstOrDefaultAsync(cancellationToken) ?? request.CustomerId;
                var prefix = $"[Sub: {subTitle}]";
                lineRemarks = string.IsNullOrWhiteSpace(master.Descr) ? prefix : $"{prefix} {master.Descr}";
            }

            var gl = await _glRepository.GetAll()
                .IgnoreQueryFilters([GlobalQueryFilterConstants.SoftDelete])
                .FirstOrDefaultAsync(x => x.VType == VType && x.VoucherNo == voucherNo && x.VSeq == seq, cancellationToken);

            if (gl is not null)
            {
                if (netLineAmt <= 0)
                {
                    await _glRepository.DeleteAsync(gl, false);
                }
                else
                {
                    gl.DeletedOn = null;
                    gl.DeletedBy = null;
                    gl.VDate = master.VDate;
                    gl.DrAccountId = effectiveDrAccount;
                    gl.CrAccountId = saleSupplyAccount;
                    gl.Amount = netLineAmt;
                    gl.Remarks = lineRemarks;
                    await _glRepository.UpdateAsync(gl, false);
                }
            }
            else if (netLineAmt > 0)
            {
                await _glRepository.AddAsync(new GlEntry
                {
                    VDate = master.VDate,
                    VTime = PakistanTime.CurrentTime,
                    VoucherNo = voucherNo,
                    VType = VType,
                    VSeq = seq,
                    DrAccountId = effectiveDrAccount,
                    CrAccountId = saleSupplyAccount,
                    Amount = netLineAmt,
                    NarrationId = master.NarrationId,
                    Remarks = lineRemarks,
                    Clear = 0
                }, false);
            }
        }

        await _saleSupplyMasterRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateCustomerLinesAsync(List<SaleSupplyCustomerLineUpdateRequest> requests, CancellationToken cancellationToken)
    {
        foreach (var item in requests)
        {
            await UpdateLineAsync(item.VoucherNo, item.Seq, item.Line, cancellationToken);
        }
    }

    public async Task<PresignedUploadUrlResponse?> GetAttachmentUploadUrlAsync(string fileName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new BadRequestException("File name is required.");

        var cleanFileName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(cleanFileName) || cleanFileName != fileName || fileName.Contains("..") || fileName.Contains('/') || fileName.Contains('\\'))
        {
            throw new BadRequestException("Invalid file name. Only plain file names without paths are allowed.");
        }

        var response = await _mediaServiceClient.GetUploadUrlAsync(cleanFileName, "sale-supplies", cancellationToken);
        return response ?? throw new InternalServerException("Failed to generate upload URL for sale supply attachment.");
    }

    public async Task<List<SaleSupplyAttachmentDto>> GetAttachmentsAsync(string voucherNo, CancellationToken cancellationToken)
    {
        var attachments = await _voucherAttachmentRepository.GetAll().AsNoTracking()
            .Where(a => a.VType == VType && a.VNo == voucherNo)
            .OrderByDescending(a => a.CreatedOn)
            .ToListAsync(cancellationToken);

        var dtos = attachments.Select(a => new SaleSupplyAttachmentDto
        {
            Id = a.Id,
            VType = a.VType,
            VNo = a.VNo,
            MediaId = a.MediaId,
            FileName = a.FileName ?? "Attachment",
            Description = a.Description,
            CreatedOn = a.CreatedOn,
            CreatedBy = a.CreatedBy
        }).ToList();

        var tasks = dtos
            .Where(x => !string.IsNullOrEmpty(x.MediaId))
            .Select(async item =>
            {
                try
                {
                    var sasResponse = await _mediaServiceClient.GetViewTokenAsync(item.MediaId!, 24, cancellationToken);
                    if (sasResponse != null)
                    {
                        item.FileUrl = sasResponse.ViewUrl;
                        item.DownloadUrl = sasResponse.DownloadUrl ?? sasResponse.ViewUrl;
                    }
                }
                catch
                {
                    // Fail-safe: continue without presigned URLs if storage service is unavailable
                }
            });

        await Task.WhenAll(tasks);
        return dtos;
    }

    public async Task<SaleSupplyAttachmentDto> AddAttachmentAsync(string voucherNo, string mediaId, string? fileName, string? description, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mediaId))
            throw new BadRequestException("Media ID is required.");

        var attachment = new VoucherAttachment
        {
            VType = VType,
            VNo = voucherNo,
            MediaId = mediaId,
            FileName = string.IsNullOrWhiteSpace(fileName) ? "Attachment" : Path.GetFileName(fileName),
            Description = description
        };

        await _voucherAttachmentRepository.AddAsync(attachment, true);

        var dto = new SaleSupplyAttachmentDto
        {
            Id = attachment.Id,
            VType = attachment.VType,
            VNo = attachment.VNo,
            MediaId = attachment.MediaId,
            FileName = attachment.FileName,
            Description = attachment.Description,
            CreatedOn = attachment.CreatedOn,
            CreatedBy = attachment.CreatedBy
        };

        try
        {
            var sasResponse = await _mediaServiceClient.GetViewTokenAsync(attachment.MediaId, 24, cancellationToken);
            if (sasResponse != null)
            {
                dto.FileUrl = sasResponse.ViewUrl;
                dto.DownloadUrl = sasResponse.DownloadUrl ?? sasResponse.ViewUrl;
            }
        }
        catch
        {
        }

        return dto;
    }

    public async Task DeleteAttachmentAsync(string voucherNo, int attachmentId, CancellationToken cancellationToken)
    {
        var attachment = await _voucherAttachmentRepository.GetAll()
            .FirstOrDefaultAsync(x => x.VType == VType && x.VNo == voucherNo && x.Id == attachmentId, cancellationToken);

        if (attachment != null)
        {
            await _voucherAttachmentRepository.DeleteAsync(attachment, true);
        }
    }
}
