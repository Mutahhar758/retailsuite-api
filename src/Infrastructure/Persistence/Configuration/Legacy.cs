using Finbuckle.MultiTenant.EntityFrameworkCore.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Retailer.Domain.Legacy;

namespace Retailer.Infrastructure.Persistence.Configuration;

public class ChartOfAccountConfig : IEntityTypeConfiguration<ChartOfAccount>
{
    public void Configure(EntityTypeBuilder<ChartOfAccount> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasOne(x => x.ParentAccount)
            .WithMany(x => x.ChildAccounts)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class BankDetailConfig : IEntityTypeConfiguration<BankDetail>
{
    public void Configure(EntityTypeBuilder<BankDetail> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.BankName).HasMaxLength(200);
        builder.Property(x => x.AccountTitle).HasMaxLength(200);
        builder.Property(x => x.AccountNumber).HasMaxLength(100);
        builder.Property(x => x.Iban).HasMaxLength(100);
        builder.Property(x => x.BranchName).HasMaxLength(200);
        builder.Property(x => x.BranchCode).HasMaxLength(50);
        builder.Property(x => x.SwiftCode).HasMaxLength(50);
        builder.Property(x => x.Currency).HasMaxLength(20);
        builder.Property(x => x.Notes).HasMaxLength(500);
    }
}

public class DefaultAccountConfig : IEntityTypeConfiguration<DefaultAccount>
{
    public void Configure(EntityTypeBuilder<DefaultAccount> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.MapAccount)
            .WithMany()
            .HasForeignKey(x => x.MapAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class GlEntryConfig : IEntityTypeConfiguration<GlEntry>
{
    public void Configure(EntityTypeBuilder<GlEntry> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VoucherNo, x.VSeq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.DrAccount)
            .WithMany()
            .HasForeignKey(x => x.DrAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CrAccount)
            .WithMany()
            .HasForeignKey(x => x.CrAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Narration)
            .WithMany(x => x.GlEntries)
            .HasForeignKey(x => x.NarrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.RecurringChainId);
    }
}

public class HrInfoConfig : IEntityTypeConfiguration<HrInfo>
{
    public void Configure(EntityTypeBuilder<HrInfo> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasOne(x => x.ExpenseAccountRef)
            .WithMany()
            .HasForeignKey(x => x.ExpenseAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PayableAccountRef)
            .WithMany()
            .HasForeignKey(x => x.PayableAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.EmploymentStatus).HasMaxLength(30).HasDefaultValue("Active");
        builder.Property(x => x.PaymentMethod).HasMaxLength(30).HasDefaultValue("Cash");
        builder.Property(x => x.Department).HasMaxLength(150);
        builder.Property(x => x.BankName).HasMaxLength(150);
        builder.Property(x => x.BankAccountTitle).HasMaxLength(200);
        builder.Property(x => x.BankAccountNo).HasMaxLength(80);
        builder.Property(x => x.Iban).HasMaxLength(80);

        builder.HasOne(x => x.SalaryStructure)
            .WithMany()
            .HasForeignKey(x => x.SalaryStructureId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.LoanReceivableAccountRef)
            .WithMany()
            .HasForeignKey(x => x.LoanReceivableAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class CustomerCategoryConfig : IEntityTypeConfiguration<CustomerCategory>
{
    public void Configure(EntityTypeBuilder<CustomerCategory> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Title).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(250);
    }
}

public class CustomerDetailConfig : IEntityTypeConfiguration<CustomerDetail>
{
    public void Configure(EntityTypeBuilder<CustomerDetail> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.SortIndex).HasPrecision(18, 4);
        builder.HasIndex(x => x.SortIndex);

        builder.HasOne(x => x.CustomerCategory)
            .WithMany()
            .HasForeignKey(x => x.CustomerCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.ParentCustomerAccountId)
            .HasColumnName("parent_customer_account_id");

        builder.HasOne(x => x.ParentCustomerAccount)
            .WithMany()
            .HasForeignKey(x => x.ParentCustomerAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ItemCustomerCategoryPriceConfig : IEntityTypeConfiguration<ItemCustomerCategoryPrice>
{
    public void Configure(EntityTypeBuilder<ItemCustomerCategoryPrice> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.ItemId, x.CustomerCategoryId }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.Property(x => x.PriRate).HasPrecision(18, 4);
        builder.Property(x => x.SecRate).HasPrecision(18, 4);

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.CustomerCategory)
            .WithMany()
            .HasForeignKey(x => x.CustomerCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ItemCategoryConfig : IEntityTypeConfiguration<ItemCategory>
{
    public void Configure(EntityTypeBuilder<ItemCategory> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.HasOne(x => x.PrepStation)
            .WithMany()
            .HasForeignKey(x => x.PrepStationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ItemDetailConfig : IEntityTypeConfiguration<ItemDetail>
{
    public void Configure(EntityTypeBuilder<ItemDetail> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.ItemType)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.QuickQtyPresets)
            .HasMaxLength(1000);

        builder.Property(x => x.AdditionalUnits)
            .HasMaxLength(2000);

        builder.Property(x => x.SortIndex).HasPrecision(18, 4);
        builder.HasIndex(x => x.SortIndex);
        builder.HasIndex(x => x.FifoRebuildFromDate);

        builder.HasOne(x => x.ItemCategory)
            .WithMany()
            .HasForeignKey(x => x.ItemCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PrimaryUnit)
            .WithMany(x => x.PrimaryUnitItems)
            .HasForeignKey(x => x.PrimaryUnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecondaryUnit)
            .WithMany(x => x.SecondaryUnitItems)
            .HasForeignKey(x => x.SecondaryUnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.DefaultUnit)
            .WithMany(x => x.DefaultUnitItems)
            .HasForeignKey(x => x.DefaultUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ItemTransactionConfig : IEntityTypeConfiguration<ItemTransaction>
{
    public void Configure(EntityTypeBuilder<ItemTransaction> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.CostPrice).HasPrecision(18, 4);
        builder.Property(x => x.CostAmount).HasPrecision(18, 2);
        builder.Property(x => x.RemainingQty).HasPrecision(18, 4).HasDefaultValue(0m);
        builder.Property(x => x.RunningQtyBalance).HasPrecision(18, 4).HasDefaultValue(0m);
        builder.Property(x => x.Rate).HasPrecision(18, 8);
        builder.Property(x => x.QtyIn).HasPrecision(18, 4);
        builder.Property(x => x.QtyOut).HasPrecision(18, 4);
        builder.Property(x => x.SecQtyIn).HasPrecision(18, 4);
        builder.Property(x => x.SecQtyOut).HasPrecision(18, 4);

        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        builder.HasIndex(x => new { x.ItemId, x.TranType, x.VDate, x.Id });
        // Covering index for O(1) stock balance lookup by item + date
        builder.HasIndex(x => new { x.ItemId, x.VDate, x.Id });
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany(x => x.ItemTransactions)
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecUnit)
            .WithMany()
            .HasForeignKey(x => x.SecUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class TransactionFifoMappingConfig : IEntityTypeConfiguration<TransactionFifoMapping>
{
    public void Configure(EntityTypeBuilder<TransactionFifoMapping> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.QtyConsumed).HasPrecision(18, 4);
        builder.Property(x => x.CostRate).HasPrecision(18, 4);
        builder.Property(x => x.CostAmount).HasPrecision(18, 2);

        builder.HasIndex(x => x.OutTransactionId);
        builder.HasIndex(x => x.InTransactionId);

        builder.HasOne(x => x.OutTransaction)
            .WithMany(x => x.OutFifoMappings)
            .HasForeignKey(x => x.OutTransactionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.InTransaction)
            .WithMany(x => x.InFifoMappings)
            .HasForeignKey(x => x.InTransactionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PayrollConfig : IEntityTypeConfiguration<Payroll>
{
    public void Configure(EntityTypeBuilder<Payroll> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VoucherNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.HrInfo)
            .WithMany()
            .HasForeignKey(x => x.HrInfoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ExpenseAccount)
            .WithMany()
            .HasForeignKey(x => x.ExpenseAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PayableAccount)
            .WithMany()
            .HasForeignKey(x => x.PayableAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseMasterConfig : IEntityTypeConfiguration<PurchaseMaster>
{
    public void Configure(EntityTypeBuilder<PurchaseMaster> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Narration)
            .WithMany(x => x.PurchaseMasters)
            .HasForeignKey(x => x.NarrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.PurchaseOrderVNo).HasMaxLength(50);
        builder.Property(x => x.JobOrderVNo).HasMaxLength(50);
        builder.HasIndex(x => x.PurchaseOrderVNo);
        builder.HasIndex(x => x.JobOrderVNo);
    }
}

public class PurchaseDetailConfig : IEntityTypeConfiguration<PurchaseDetail>
{
    public void Configure(EntityTypeBuilder<PurchaseDetail> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();
        builder.Property(x => x.Qty).HasPrecision(18, 4);
        builder.Property(x => x.SecQty).HasPrecision(18, 4);
        builder.Property(x => x.QtyInPack).HasPrecision(18, 4);
        builder.Property(x => x.Amount).HasPrecision(18, 2);

        builder.HasOne(x => x.PurchaseMaster)
            .WithMany(x => x.Details)
            .HasForeignKey(x => x.PurchaseMasterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany(x => x.PurchaseDetails)
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecUnit)
            .WithMany()
            .HasForeignKey(x => x.SecUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseRetMasterConfig : IEntityTypeConfiguration<PurchaseRetMaster>
{
    public void Configure(EntityTypeBuilder<PurchaseRetMaster> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Narration)
            .WithMany(x => x.PurchaseRetMasters)
            .HasForeignKey(x => x.NarrationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseRetDetailConfig : IEntityTypeConfiguration<PurchaseRetDetail>
{
    public void Configure(EntityTypeBuilder<PurchaseRetDetail> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();
        builder.Property(x => x.Qty).HasPrecision(18, 4);
        builder.Property(x => x.SecQty).HasPrecision(18, 4);
        builder.Property(x => x.QtyInPack).HasPrecision(18, 4);
        builder.Property(x => x.Amount).HasPrecision(18, 2);

        builder.HasOne(x => x.PurchaseRetMaster)
            .WithMany(x => x.Details)
            .HasForeignKey(x => x.PurchaseRetMasterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany(x => x.PurchaseRetDetails)
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecUnit)
            .WithMany()
            .HasForeignKey(x => x.SecUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleMasterConfig : IEntityTypeConfiguration<SaleMaster>
{
    public void Configure(EntityTypeBuilder<SaleMaster> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Narration)
            .WithMany(x => x.SaleMasters)
            .HasForeignKey(x => x.NarrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(x => x.SaleOrderVNo).HasMaxLength(50);
        builder.Property(x => x.JobOrderVNo).HasMaxLength(50);
        builder.HasIndex(x => x.SaleOrderVNo);
        builder.HasIndex(x => x.JobOrderVNo);
    }
}

public class SaleConfig : IEntityTypeConfiguration<Sale>
{
    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();
        builder.Property(x => x.Qty).HasPrecision(18, 4);
        builder.Property(x => x.SecQty).HasPrecision(18, 4);
        builder.Property(x => x.QtyInPack).HasPrecision(18, 4);
        builder.Property(x => x.Packing).HasPrecision(18, 4);
        builder.Property(x => x.GrossRate).HasPrecision(18, 8).HasDefaultValue(0m);
        builder.Property(x => x.Discount).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.Carriage).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.Amount).HasPrecision(18, 2).HasDefaultValue(0m);

        builder.HasOne(x => x.SaleMaster)
            .WithMany(x => x.Details)
            .HasForeignKey(x => x.SaleMasterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany(x => x.Sales)
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecUnit)
            .WithMany()
            .HasForeignKey(x => x.SecUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SalePaymentConfig : IEntityTypeConfiguration<SalePayment>
{
    public void Configure(EntityTypeBuilder<SalePayment> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();
        builder.Property(x => x.Amount).HasPrecision(18, 2);

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchasePaymentConfig : IEntityTypeConfiguration<PurchasePayment>
{
    public void Configure(EntityTypeBuilder<PurchasePayment> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();
        builder.Property(x => x.Amount).HasPrecision(18, 2);

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleRetMasterConfig : IEntityTypeConfiguration<SaleRetMaster>
{
    public void Configure(EntityTypeBuilder<SaleRetMaster> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Narration)
            .WithMany(x => x.SaleRetMasters)
            .HasForeignKey(x => x.NarrationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleRetDetailConfig : IEntityTypeConfiguration<SaleRetDetail>
{
    public void Configure(EntityTypeBuilder<SaleRetDetail> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();
        builder.Property(x => x.Qty).HasPrecision(18, 4);
        builder.Property(x => x.SecQty).HasPrecision(18, 4);
        builder.Property(x => x.QtyInPack).HasPrecision(18, 4);
        builder.Property(x => x.Packing).HasPrecision(18, 4);
        builder.Property(x => x.Amount).HasPrecision(18, 2);

        builder.HasOne(x => x.SaleRetMaster)
            .WithMany(x => x.Details)
            .HasForeignKey(x => x.SaleRetMasterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany(x => x.SaleRetDetails)
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecUnit)
            .WithMany()
            .HasForeignKey(x => x.SecUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleSupplyMasterConfig : IEntityTypeConfiguration<SaleSupplyMaster>
{
    public void Configure(EntityTypeBuilder<SaleSupplyMaster> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Narration)
            .WithMany(x => x.SaleSupplyMasters)
            .HasForeignKey(x => x.NarrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SupplyOrderMaster)
            .WithMany()
            .HasForeignKey(x => x.SupplyOrderMasterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.RecurringChainId);
    }
}

public class SaleSupplyDetailConfig : IEntityTypeConfiguration<SaleSupplyDetail>
{
    public void Configure(EntityTypeBuilder<SaleSupplyDetail> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();
        builder.Property(x => x.Qty).HasPrecision(18, 4);
        builder.Property(x => x.SecQty).HasPrecision(18, 4);
        builder.Property(x => x.QtyInPack).HasPrecision(18, 4);
        builder.Property(x => x.Packing).HasPrecision(18, 4);
        builder.Property(x => x.GrossRate).HasPrecision(18, 8).HasDefaultValue(0m);
        builder.Property(x => x.Discount).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.AddLess).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.Carriage).HasPrecision(18, 2).HasDefaultValue(0m);
        builder.Property(x => x.Amount).HasPrecision(18, 2).HasDefaultValue(0m);

        builder.HasOne(x => x.SaleSupplyMaster)
            .WithMany(x => x.Details)
            .HasForeignKey(x => x.SaleSupplyMasterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CustomerAccount)
            .WithMany()
            .HasForeignKey(x => x.CustomerAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany(x => x.SaleSupplyDetails)
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecUnit)
            .WithMany()
            .HasForeignKey(x => x.SecUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class VoucherAttachmentConfig : IEntityTypeConfiguration<VoucherAttachment>
{
    public void Configure(EntityTypeBuilder<VoucherAttachment> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.MediaId).HasMaxLength(100).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(255);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => new { x.VType, x.VNo });
        mtBuilder.AdjustUniqueIndexes();
    }
}

public class StockAdjMasterConfig : IEntityTypeConfiguration<StockAdjMaster>
{
    public void Configure(EntityTypeBuilder<StockAdjMaster> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Narration)
            .WithMany(x => x.StockAdjMasters)
            .HasForeignKey(x => x.NarrationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockAdjDetailConfig : IEntityTypeConfiguration<StockAdjDetail>
{
    public void Configure(EntityTypeBuilder<StockAdjDetail> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();
        builder.Property(x => x.QtyIn).HasPrecision(18, 4);
        builder.Property(x => x.QtyOut).HasPrecision(18, 4);
        builder.Property(x => x.SecQtyIn).HasPrecision(18, 4);
        builder.Property(x => x.SecQtyOut).HasPrecision(18, 4);
        builder.Property(x => x.QtyInPack).HasPrecision(18, 4);
        builder.Property(x => x.Packing).HasPrecision(18, 4);

        builder.HasOne(x => x.StockAdjMaster)
            .WithMany(x => x.Details)
            .HasForeignKey(x => x.StockAdjMasterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecUnit)
            .WithMany()
            .HasForeignKey(x => x.SecUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SupplyOrderMasterConfig : IEntityTypeConfiguration<SupplyOrderMaster>
{
    public void Configure(EntityTypeBuilder<SupplyOrderMaster> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
    }
}

public class SupplyOrderDetailConfig : IEntityTypeConfiguration<SupplyOrderDetail>
{
    public void Configure(EntityTypeBuilder<SupplyOrderDetail> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.HasOne(x => x.SupplyOrderMaster)
            .WithMany(x => x.Details)
            .HasForeignKey(x => x.SupplyOrderMasterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CustomerAccount)
            .WithMany()
            .HasForeignKey(x => x.CustomerAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class CompanyDetailConfig : IEntityTypeConfiguration<CompanyDetail>
{
    public void Configure(EntityTypeBuilder<CompanyDetail> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
    }
}

public class NarrationConfig : IEntityTypeConfiguration<Narration>
{
    public void Configure(EntityTypeBuilder<Narration> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}

public class SupplierDetailConfig : IEntityTypeConfiguration<SupplierDetail>
{
    public void Configure(EntityTypeBuilder<SupplierDetail> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.SortIndex).HasPrecision(18, 4);
        builder.HasIndex(x => x.SortIndex);
    }
}

public class UnitConfig : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ShortTitle).HasMaxLength(20);
        builder.Property(x => x.ConversionRatio).HasPrecision(18, 4);

        builder.HasOne(x => x.ParentUnit)
            .WithMany(x => x.ChildUnits)
            .HasForeignKey(x => x.ParentUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PrepStationConfig : IEntityTypeConfiguration<PrepStation>
{
    public void Configure(EntityTypeBuilder<PrepStation> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();
    }
}

public class DiningTableConfig : IEntityTypeConfiguration<DiningTable>
{
    public void Configure(EntityTypeBuilder<DiningTable> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
    }
}

public class KotOrderConfig : IEntityTypeConfiguration<KotOrder>
{
    public void Configure(EntityTypeBuilder<KotOrder> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Table)
            .WithMany()
            .HasForeignKey(x => x.TableId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class KotOrderItemConfig : IEntityTypeConfiguration<KotOrderItem>
{
    public void Configure(EntityTypeBuilder<KotOrderItem> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        mtBuilder.AdjustUniqueIndexes();
        builder.Property(x => x.Qty).HasPrecision(18, 4);

        builder.HasOne(x => x.KotOrder)
            .WithMany(x => x.Details)
            .HasForeignKey(x => x.KotOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class CustomerSupplyItemConfig : IEntityTypeConfiguration<CustomerSupplyItem>
{
    public void Configure(EntityTypeBuilder<CustomerSupplyItem> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.HasIndex(x => new { x.CustomerAccountId, x.ItemId }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.Property(x => x.Qty).HasPrecision(18, 4);
        builder.Property(x => x.SecQty).HasPrecision(18, 4);
        builder.Property(x => x.Rate).HasPrecision(18, 8);
        builder.Property(x => x.AddLess).HasPrecision(18, 4);
        builder.Property(x => x.Carriage).HasPrecision(18, 4);
        builder.Property(x => x.Discount).HasPrecision(18, 4);

        builder.HasOne(x => x.CustomerAccount)
            .WithMany()
            .HasForeignKey(x => x.CustomerAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SettingConfig : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Key).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Value).HasMaxLength(1000);
        builder.Property(x => x.Description).HasMaxLength(250);
        builder.Property(x => x.Category).HasMaxLength(50);
        builder.HasIndex(x => x.Key).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();
    }
}

public class PosTerminalConfig : IEntityTypeConfiguration<PosTerminal>
{
    public void Configure(EntityTypeBuilder<PosTerminal> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.MachineId).HasMaxLength(64).IsRequired();
        builder.Property(x => x.TerminalCode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.MachineName).HasMaxLength(250);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.HasIndex(x => x.MachineId).IsUnique().HasSoftDeleteFilter();
        builder.HasIndex(x => x.TerminalCode).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();
    }
}

// ---------------------------------------------------------------------------
// Mobile Shop & Repair Management module configurations
// ---------------------------------------------------------------------------

public class BrandConfig : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Title).HasMaxLength(50).IsRequired();
    }
}

public class RepairJobConfig : IEntityTypeConfiguration<RepairJob>
{
    public void Configure(EntityTypeBuilder<RepairJob> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.CustomerAcc).IsRequired();
        builder.Property(x => x.DeviceModel).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Imei).HasMaxLength(25);
        builder.Property(x => x.FaultDescription).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();

        builder.HasOne(x => x.CustomerAccount)
            .WithMany()
            .HasForeignKey(x => x.CustomerAcc)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Brand)
            .WithMany()
            .HasForeignKey(x => x.BrandId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AssignedTechnician)
            .WithMany()
            .HasForeignKey(x => x.AssignedTechnicianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Parts)
            .WithOne(x => x.RepairJob)
            .HasForeignKey(x => x.JobNo)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Services)
            .WithOne(x => x.RepairJob)
            .HasForeignKey(x => x.JobNo)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RepairJobPartConfig : IEntityTypeConfiguration<RepairJobPart>
{
    public void Configure(EntityTypeBuilder<RepairJobPart> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.JobNo).IsRequired();
        builder.Property(x => x.ItemId).IsRequired();

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RepairJobServiceItemConfig : IEntityTypeConfiguration<RepairJobServiceItem>
{
    public void Configure(EntityTypeBuilder<RepairJobServiceItem> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.JobNo).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(200).IsRequired();

        builder.HasOne(x => x.ServiceItem)
            .WithMany()
            .HasForeignKey(x => x.ServiceItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ImeiCostAdditionConfig : IEntityTypeConfiguration<ImeiCostAddition>
{
    public void Configure(EntityTypeBuilder<ImeiCostAddition> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Imei).HasMaxLength(25).IsRequired();
        builder.Property(x => x.ExpenseType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(200).IsRequired();

        builder.HasOne(x => x.PaidFrom)
            .WithMany()
            .HasForeignKey(x => x.PaidFromAccount)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.ConsumedItem)
            .WithMany()
            .HasForeignKey(x => x.ConsumedItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RecurringChainConfig : IEntityTypeConfiguration<RecurringChain>
{
    public void Configure(EntityTypeBuilder<RecurringChain> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.VoucherType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Frequency).HasMaxLength(20).IsRequired();
        builder.Property(x => x.DaysOfWeek).HasMaxLength(30);
        builder.Property(x => x.Interval).HasDefaultValue(1);
        builder.Property(x => x.LastVoucherNo).HasMaxLength(50);
        builder.Property(x => x.Notes).HasMaxLength(500);
    }
}

public class BomMasterConfig : IEntityTypeConfiguration<BomMaster>
{
    public void Configure(EntityTypeBuilder<BomMaster> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.FinishedItemId).IsRequired();
        builder.Property(x => x.OutputQty).HasPrecision(18, 4);
        builder.Property(x => x.LaborCost).HasPrecision(18, 4);
        builder.Property(x => x.OverheadCost).HasPrecision(18, 4);
        builder.Property(x => x.PackagingCost).HasPrecision(18, 4);

        builder.HasOne(x => x.FinishedItem)
            .WithMany()
            .HasForeignKey(x => x.FinishedItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany()
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Details)
            .WithOne(x => x.BomMaster)
            .HasForeignKey(x => x.BomMasterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Expenses)
            .WithOne(x => x.BomMaster)
            .HasForeignKey(x => x.BomMasterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class BomExpenseConfig : IEntityTypeConfiguration<BomExpense>
{
    public void Configure(EntityTypeBuilder<BomExpense> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CalculationType).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Rate).HasPrecision(18, 4);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class BomDetailConfig : IEntityTypeConfiguration<BomDetail>
{
    public void Configure(EntityTypeBuilder<BomDetail> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.RawItemId).IsRequired();
        builder.Property(x => x.Qty).HasPrecision(18, 4);
        builder.Property(x => x.ScrapPercentage).HasPrecision(5, 2);

        builder.HasOne(x => x.RawItem)
            .WithMany()
            .HasForeignKey(x => x.RawItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany()
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProductionMasterConfig : IEntityTypeConfiguration<ProductionMaster>
{
    public void Configure(EntityTypeBuilder<ProductionMaster> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.VType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.VNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.TargetQty).HasPrecision(18, 4);
        builder.Property(x => x.ProducedQty).HasPrecision(18, 4);
        builder.Property(x => x.TotalMaterialCost).HasPrecision(18, 4);
        builder.Property(x => x.TotalOverheadCost).HasPrecision(18, 4);
        builder.Property(x => x.TotalProductionCost).HasPrecision(18, 4);
        builder.Property(x => x.UnitProductionCost).HasPrecision(18, 4);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.PurchaseSupplierAccountId).HasMaxLength(50);
        builder.Property(x => x.PurchaseScope).HasMaxLength(30);
        builder.Property(x => x.LinkedPurchaseVoucherNo).HasMaxLength(50);

        builder.HasIndex(x => new { x.VType, x.VNo }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.FinishedItem)
            .WithMany()
            .HasForeignKey(x => x.FinishedItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.BomMaster)
            .WithMany()
            .HasForeignKey(x => x.BomMasterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany()
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Narration)
            .WithMany()
            .HasForeignKey(x => x.NarrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Details)
            .WithOne(x => x.ProductionMaster)
            .HasForeignKey(x => x.ProductionMasterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Expenses)
            .WithOne(x => x.ProductionMaster)
            .HasForeignKey(x => x.ProductionMasterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProductionExpenseConfig : IEntityTypeConfiguration<ProductionExpense>
{
    public void Configure(EntityTypeBuilder<ProductionExpense> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.VType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.VNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.CalculationType).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Rate).HasPrecision(18, 4);
        builder.Property(x => x.PlannedAmount).HasPrecision(18, 4);
        builder.Property(x => x.ActualAmount).HasPrecision(18, 4);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProductionDetailConfig : IEntityTypeConfiguration<ProductionDetail>
{
    public void Configure(EntityTypeBuilder<ProductionDetail> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.VType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.VNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.RawItemId).IsRequired();
        builder.Property(x => x.PlannedQty).HasPrecision(18, 4);
        builder.Property(x => x.ActualQty).HasPrecision(18, 4);
        builder.Property(x => x.UnitCost).HasPrecision(18, 4);
        builder.Property(x => x.TotalCost).HasPrecision(18, 4);

        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.RawItem)
            .WithMany()
            .HasForeignKey(x => x.RawItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany()
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleOrderMasterConfig : IEntityTypeConfiguration<SaleOrderMaster>
{
    public void Configure(EntityTypeBuilder<SaleOrderMaster> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.VType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.VNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ReferenceNo).HasMaxLength(100);
        builder.Property(x => x.Descr).HasMaxLength(500);
        builder.Property(x => x.AdvanceVoucherNo).HasMaxLength(50);
        builder.Property(x => x.ApprovedBy).HasMaxLength(256);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.Discount).HasPrecision(18, 4);
        builder.Property(x => x.NetAmount).HasPrecision(18, 4);
        builder.Property(x => x.AdvanceAmount).HasPrecision(18, 4);

        builder.HasIndex(x => new { x.VType, x.VNo }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Narration)
            .WithMany()
            .HasForeignKey(x => x.NarrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Details)
            .WithOne(x => x.SaleOrderMaster)
            .HasForeignKey(x => x.SaleOrderMasterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class SaleOrderDetailConfig : IEntityTypeConfiguration<SaleOrderDetail>
{
    public void Configure(EntityTypeBuilder<SaleOrderDetail> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.VType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.VNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ItemId).IsRequired();
        builder.Property(x => x.QtyInPack).HasPrecision(18, 4);
        builder.Property(x => x.Packing).HasPrecision(18, 4);
        builder.Property(x => x.Qty).HasPrecision(18, 4);
        builder.Property(x => x.FulfilledQty).HasPrecision(18, 4);
        builder.Property(x => x.GrossRate).HasPrecision(18, 4);
        builder.Property(x => x.Discount).HasPrecision(18, 4);
        builder.Property(x => x.Carriage).HasPrecision(18, 4);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.SecQty).HasPrecision(18, 4);
        builder.Property(x => x.SecRate).HasPrecision(18, 4);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany()
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecUnit)
            .WithMany()
            .HasForeignKey(x => x.SecUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseOrderMasterConfig : IEntityTypeConfiguration<PurchaseOrderMaster>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderMaster> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.VType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.VNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ReferenceNo).HasMaxLength(100);
        builder.Property(x => x.JobOrderVNo).HasMaxLength(50);
        builder.Property(x => x.Descr).HasMaxLength(500);
        builder.Property(x => x.AdvanceVoucherNo).HasMaxLength(50);
        builder.Property(x => x.ApprovedBy).HasMaxLength(256);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.Discount).HasPrecision(18, 4);
        builder.Property(x => x.NetAmount).HasPrecision(18, 4);
        builder.Property(x => x.AdvanceAmount).HasPrecision(18, 4);

        builder.HasIndex(x => new { x.VType, x.VNo }).IsUnique().HasSoftDeleteFilter();
        builder.HasIndex(x => x.JobOrderVNo);
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Account)
            .WithMany()
            .HasForeignKey(x => x.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Narration)
            .WithMany()
            .HasForeignKey(x => x.NarrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Details)
            .WithOne(x => x.PurchaseOrderMaster)
            .HasForeignKey(x => x.PurchaseOrderMasterId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PurchaseOrderDetailConfig : IEntityTypeConfiguration<PurchaseOrderDetail>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderDetail> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.VType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.VNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ItemId).IsRequired();
        builder.Property(x => x.QtyInPack).HasPrecision(18, 4);
        builder.Property(x => x.Packing).HasPrecision(18, 4);
        builder.Property(x => x.Qty).HasPrecision(18, 4);
        builder.Property(x => x.ReceivedQty).HasPrecision(18, 4);
        builder.Property(x => x.Rate).HasPrecision(18, 4);
        builder.Property(x => x.AddLess).HasPrecision(18, 4);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.SecQty).HasPrecision(18, 4);
        builder.Property(x => x.SecRate).HasPrecision(18, 4);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany()
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecUnit)
            .WithMany()
            .HasForeignKey(x => x.SecUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class JobOrderConfig : IEntityTypeConfiguration<JobOrder>
{
    public void Configure(EntityTypeBuilder<JobOrder> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.VType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.VNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(250).IsRequired();
        builder.Property(x => x.SaleOrderVNo).HasMaxLength(50);
        builder.Property(x => x.CurrentStage).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ApprovedBy).HasMaxLength(256);
        builder.Property(x => x.Remarks).HasMaxLength(1000);

        builder.HasIndex(x => new { x.VType, x.VNo }).IsUnique().HasSoftDeleteFilter();
        builder.HasIndex(x => x.SaleOrderVNo);
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.CustomerAccount)
            .WithMany()
            .HasForeignKey(x => x.CustomerAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.AssignedTo)
            .WithMany()
            .HasForeignKey(x => x.AssignedToHrId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Details)
            .WithOne(x => x.JobOrder)
            .HasForeignKey(x => x.JobOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.ProgressLogs)
            .WithOne(x => x.JobOrder)
            .HasForeignKey(x => x.JobOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Expenses)
            .WithOne(x => x.JobOrder)
            .HasForeignKey(x => x.JobOrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class JobOrderItemConfig : IEntityTypeConfiguration<JobOrderItem>
{
    public void Configure(EntityTypeBuilder<JobOrderItem> builder)
    {
        var mtBuilder = builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.VType).HasMaxLength(10).IsRequired();
        builder.Property(x => x.VNo).HasMaxLength(50).IsRequired();
        builder.Property(x => x.ItemId).IsRequired();
        builder.Property(x => x.OrderedQty).HasPrecision(18, 4);
        builder.Property(x => x.ProcuredQty).HasPrecision(18, 4);
        builder.Property(x => x.ReceivedQty).HasPrecision(18, 4);
        builder.Property(x => x.DeliveredQty).HasPrecision(18, 4);
        builder.Property(x => x.SaleRate).HasPrecision(18, 4);
        builder.Property(x => x.EstimatedCostRate).HasPrecision(18, 4);
        builder.Property(x => x.Remarks).HasMaxLength(500);

        builder.HasIndex(x => new { x.VType, x.VNo, x.Seq }).IsUnique().HasSoftDeleteFilter();
        mtBuilder.AdjustUniqueIndexes();

        builder.HasOne(x => x.Item)
            .WithMany()
            .HasForeignKey(x => x.ItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany()
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class JobOrderProgressLogConfig : IEntityTypeConfiguration<JobOrderProgressLog>
{
    public void Configure(EntityTypeBuilder<JobOrderProgressLog> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Stage).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EventType).HasMaxLength(50).IsRequired();
        builder.Property(x => x.LinkedVType).HasMaxLength(10);
        builder.Property(x => x.LinkedVNo).HasMaxLength(50);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.Property(x => x.LoggedBy).HasMaxLength(256).IsRequired();
        builder.HasIndex(x => x.JobOrderId);
    }
}

public class JobOrderExpenseConfig : IEntityTypeConfiguration<JobOrderExpense>
{
    public void Configure(EntityTypeBuilder<JobOrderExpense> builder)
    {
        builder.IsMultiTenant();
        builder.Property(x => x.Id).ValueGeneratedOnAdd();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.VoucherNo).HasMaxLength(50);
        builder.Property(x => x.Remarks).HasMaxLength(500);
        builder.HasIndex(x => x.JobOrderId);

        builder.HasOne(x => x.ExpenseAccount)
            .WithMany()
            .HasForeignKey(x => x.ExpenseAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal static class IndexBuilderExtensions
{
    /// <summary>
    /// Filters out soft-deleted records from unique indexes (compatible with both SQL Server 2012+ and PostgreSQL).
    /// </summary>
    public static IndexBuilder HasSoftDeleteFilter(this IndexBuilder builder) =>
        builder.HasFilter("deleted_on IS NULL");
}
