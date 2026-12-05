using System.Collections.ObjectModel;

namespace Retailer.Shared.Authorization;

public static class AppAction
{
    public const string View = nameof(View);
    public const string Search = nameof(Search);
    public const string Create = nameof(Create);
    public const string Update = nameof(Update);
    public const string Delete = nameof(Delete);
    public const string Export = nameof(Export);
    public const string Print = nameof(Print);
    public const string Approve = nameof(Approve);
}

public static class AppResource
{
    public const string Users = nameof(Users);
    public const string Roles = nameof(Roles);
    public const string Dashboard = nameof(Dashboard);
    public const string PrinterSettings = nameof(PrinterSettings);
    public const string Settings = nameof(Settings);
    public const string ChartOfAccounts = nameof(ChartOfAccounts);
    public const string DetailAccounts = nameof(DetailAccounts);
    public const string Customers = nameof(Customers);
    public const string CustomerCategories = nameof(CustomerCategories);
    public const string Vendors = nameof(Vendors);
    public const string InventoryItems = nameof(InventoryItems);
    public const string ItemCategories = nameof(ItemCategories);
    public const string Units = nameof(Units);
    public const string Narrations = nameof(Narrations);
    public const string HRInfo = nameof(HRInfo);
    public const string SupplyOrders = nameof(SupplyOrders);
    public const string OpeningBalances = nameof(OpeningBalances);
    public const string PaymentVouchers = nameof(PaymentVouchers);
    public const string ReceiptVouchers = nameof(ReceiptVouchers);
    public const string JournalVouchers = nameof(JournalVouchers);
    public const string Purchases = nameof(Purchases);
    public const string Sales = nameof(Sales);
    public const string POSSales = nameof(POSSales);
    public const string SaleSupplies = nameof(SaleSupplies);
    public const string PurchaseReturns = nameof(PurchaseReturns);
    public const string SaleReturns = nameof(SaleReturns);
    public const string StockAdjustments = nameof(StockAdjustments);
    public const string BankReconciliations = nameof(BankReconciliations);
    public const string Payrolls = nameof(Payrolls);
    public const string KotOrders = nameof(KotOrders);
    public const string DiningTables = nameof(DiningTables);
    public const string PrepStations = nameof(PrepStations);
    public const string AccountStatement = nameof(AccountStatement);
    public const string AccountStatementWithDue = nameof(AccountStatementWithDue);
    public const string AccountBalance = nameof(AccountBalance);
    public const string TrialBalance = nameof(TrialBalance);
    public const string StockBalance = nameof(StockBalance);
    public const string StockLedger = nameof(StockLedger);
    public const string IncomeSummary = nameof(IncomeSummary);
    public const string ProfitByCustomer = nameof(ProfitByCustomer);
    public const string ProfitByItem = nameof(ProfitByItem);
    public const string SaleSummary = nameof(SaleSummary);
    public const string PurchaseSummary = nameof(PurchaseSummary);
    public const string BalanceSheet = nameof(BalanceSheet);
    public const string CustomerBill = nameof(CustomerBill);
    public const string VendorBill = nameof(VendorBill);
    public const string PurchaseSupplyComparison = nameof(PurchaseSupplyComparison);
    public const string CustomerBalanceRecovery = nameof(CustomerBalanceRecovery);
    public const string EnvelopeReport = nameof(EnvelopeReport);
    public const string BarcodeReport = nameof(BarcodeReport);
    public const string ShipmentLabelReport = nameof(ShipmentLabelReport);
    public const string MiscReports = nameof(MiscReports);
    public const string Brands = nameof(Brands);
    public const string RepairJobs = nameof(RepairJobs);
    public const string ImeiStock = nameof(ImeiStock);
    public const string WarrantyLookup = nameof(WarrantyLookup);
    public const string RecurringVouchers = nameof(RecurringVouchers);
    public const string BillOfMaterials = nameof(BillOfMaterials);
    public const string Manufacturing = nameof(Manufacturing);
    public const string BankAccounts = nameof(BankAccounts);
    public const string PayrollComponents = nameof(PayrollComponents);
    public const string SalaryStructures = nameof(SalaryStructures);
    public const string EmployeeLoans = nameof(EmployeeLoans);
    public const string PayrollRuns = nameof(PayrollRuns);
    public const string PayrollDisbursements = nameof(PayrollDisbursements);
    public const string AccountingPeriods = nameof(AccountingPeriods);
    public const string SaleOrders = nameof(SaleOrders);
    public const string PurchaseOrders = nameof(PurchaseOrders);
    public const string JobOrders = nameof(JobOrders);
}

public static class AppPermissions
{
    private static readonly AppPermission[] _all = new AppPermission[]
    {
        // Users
        new("View Users", AppAction.View, AppResource.Users),
        new("Search Users", AppAction.Search, AppResource.Users),
        new("Create Users", AppAction.Create, AppResource.Users),
        new("Update Users", AppAction.Update, AppResource.Users),
        new("Delete Users", AppAction.Delete, AppResource.Users),

        // Roles
        new("View Roles", AppAction.View, AppResource.Roles),
        new("Search Roles", AppAction.Search, AppResource.Roles),
        new("Create Roles", AppAction.Create, AppResource.Roles),
        new("Update Roles", AppAction.Update, AppResource.Roles),
        new("Delete Roles", AppAction.Delete, AppResource.Roles),

        // Dashboard
        new("View Dashboard", AppAction.View, AppResource.Dashboard, IsBasic: true),


        // Account Statement
        new("View Account Statement", AppAction.View, AppResource.AccountStatement),
        new("Export Account Statement", AppAction.Export, AppResource.AccountStatement),

        // Account Statement With Due
        new("View Account Statement With Due", AppAction.View, AppResource.AccountStatementWithDue),
        new("Export Account Statement With Due", AppAction.Export, AppResource.AccountStatementWithDue),

        // Account Balance
        new("View Account Balance", AppAction.View, AppResource.AccountBalance),
        new("Export Account Balance", AppAction.Export, AppResource.AccountBalance),

        // Trial Balance
        new("View Trial Balance", AppAction.View, AppResource.TrialBalance),
        new("Export Trial Balance", AppAction.Export, AppResource.TrialBalance),

        // Stock Balance
        new("View Stock Balance", AppAction.View, AppResource.StockBalance),
        new("Export Stock Balance", AppAction.Export, AppResource.StockBalance),

        // Stock Ledger
        new("View Stock Ledger", AppAction.View, AppResource.StockLedger),
        new("Export Stock Ledger", AppAction.Export, AppResource.StockLedger),

        // Income Summary
        new("View Income Summary", AppAction.View, AppResource.IncomeSummary),
        new("Export Income Summary", AppAction.Export, AppResource.IncomeSummary),

        // Profit by Customer
        new("View Profit By Customer", AppAction.View, AppResource.ProfitByCustomer),
        new("Export Profit By Customer", AppAction.Export, AppResource.ProfitByCustomer),

        // Profit by Item
        new("View Profit By Item", AppAction.View, AppResource.ProfitByItem),
        new("Export Profit By Item", AppAction.Export, AppResource.ProfitByItem),

        // Sale Summary
        new("View Sale Summary", AppAction.View, AppResource.SaleSummary),
        new("Export Sale Summary", AppAction.Export, AppResource.SaleSummary),

        // Purchase Summary
        new("View Purchase Summary", AppAction.View, AppResource.PurchaseSummary),
        new("Export Purchase Summary", AppAction.Export, AppResource.PurchaseSummary),

        // Balance Sheet
        new("View Balance Sheet", AppAction.View, AppResource.BalanceSheet),
        new("Export Balance Sheet", AppAction.Export, AppResource.BalanceSheet),

        // Customer Bill
        new("View Customer Bill", AppAction.View, AppResource.CustomerBill),
        new("Export Customer Bill", AppAction.Export, AppResource.CustomerBill),

        // Vendor Bill
        new("View Vendor Bill", AppAction.View, AppResource.VendorBill),
        new("Export Vendor Bill", AppAction.Export, AppResource.VendorBill),

        // Purchase vs Supply Comparison
        new("View Purchase vs Supply Comparison", AppAction.View, AppResource.PurchaseSupplyComparison),
        new("Export Purchase vs Supply Comparison", AppAction.Export, AppResource.PurchaseSupplyComparison),

        // Customer Balance Recovery
        new("View Customer Balance Recovery", AppAction.View, AppResource.CustomerBalanceRecovery),
        new("Export Customer Balance Recovery", AppAction.Export, AppResource.CustomerBalanceRecovery),

        // Desktop Miscellaneous Reports
        new("View Misc Reports", AppAction.View, AppResource.MiscReports),
        new("Export Misc Reports", AppAction.Export, AppResource.MiscReports),

        new("View Envelope Report", AppAction.View, AppResource.EnvelopeReport),
        new("Export Envelope Report", AppAction.Export, AppResource.EnvelopeReport),

        new("View Barcode Report", AppAction.View, AppResource.BarcodeReport),
        new("Export Barcode Report", AppAction.Export, AppResource.BarcodeReport),

        new("View Shipment Label Report", AppAction.View, AppResource.ShipmentLabelReport),
        new("Export Shipment Label Report", AppAction.Export, AppResource.ShipmentLabelReport),

        // PrinterSettings
        new("View PrinterSettings", AppAction.View, AppResource.PrinterSettings),
        new("Update PrinterSettings", AppAction.Update, AppResource.PrinterSettings),

        // Settings
        new("View Settings", AppAction.View, AppResource.Settings, IsBasic: true),
        new("Update Settings", AppAction.Update, AppResource.Settings),

        // ChartOfAccounts
        new("View ChartOfAccounts", AppAction.View, AppResource.ChartOfAccounts),
        new("Search ChartOfAccounts", AppAction.Search, AppResource.ChartOfAccounts),
        new("Create ChartOfAccounts", AppAction.Create, AppResource.ChartOfAccounts),
        new("Update ChartOfAccounts", AppAction.Update, AppResource.ChartOfAccounts),
        new("Delete ChartOfAccounts", AppAction.Delete, AppResource.ChartOfAccounts),
        new("Export ChartOfAccounts", AppAction.Export, AppResource.ChartOfAccounts),

        // DetailAccounts
        new("View DetailAccounts", AppAction.View, AppResource.DetailAccounts),
        new("Search DetailAccounts", AppAction.Search, AppResource.DetailAccounts),
        new("Create DetailAccounts", AppAction.Create, AppResource.DetailAccounts),
        new("Update DetailAccounts", AppAction.Update, AppResource.DetailAccounts),
        new("Delete DetailAccounts", AppAction.Delete, AppResource.DetailAccounts),
        new("Export DetailAccounts", AppAction.Export, AppResource.DetailAccounts),

        // Customers
        new("View Customers", AppAction.View, AppResource.Customers),
        new("Search Customers", AppAction.Search, AppResource.Customers),
        new("Create Customers", AppAction.Create, AppResource.Customers),
        new("Update Customers", AppAction.Update, AppResource.Customers),
        new("Delete Customers", AppAction.Delete, AppResource.Customers),
        new("Export Customers", AppAction.Export, AppResource.Customers),

        // Vendors
        new("View Vendors", AppAction.View, AppResource.Vendors),
        new("Search Vendors", AppAction.Search, AppResource.Vendors),
        new("Create Vendors", AppAction.Create, AppResource.Vendors),
        new("Update Vendors", AppAction.Update, AppResource.Vendors),
        new("Delete Vendors", AppAction.Delete, AppResource.Vendors),
        new("Export Vendors", AppAction.Export, AppResource.Vendors),

        // InventoryItems
        new("View InventoryItems", AppAction.View, AppResource.InventoryItems),
        new("Search InventoryItems", AppAction.Search, AppResource.InventoryItems),
        new("Create InventoryItems", AppAction.Create, AppResource.InventoryItems),
        new("Update InventoryItems", AppAction.Update, AppResource.InventoryItems),
        new("Delete InventoryItems", AppAction.Delete, AppResource.InventoryItems),
        new("Export InventoryItems", AppAction.Export, AppResource.InventoryItems),

        // CustomerCategories
        new("View CustomerCategories", AppAction.View, AppResource.CustomerCategories),
        new("Search CustomerCategories", AppAction.Search, AppResource.CustomerCategories),
        new("Create CustomerCategories", AppAction.Create, AppResource.CustomerCategories),
        new("Update CustomerCategories", AppAction.Update, AppResource.CustomerCategories),
        new("Delete CustomerCategories", AppAction.Delete, AppResource.CustomerCategories),

        // ItemCategories
        new("View ItemCategories", AppAction.View, AppResource.ItemCategories),
        new("Search ItemCategories", AppAction.Search, AppResource.ItemCategories),
        new("Create ItemCategories", AppAction.Create, AppResource.ItemCategories),
        new("Update ItemCategories", AppAction.Update, AppResource.ItemCategories),
        new("Delete ItemCategories", AppAction.Delete, AppResource.ItemCategories),

        // Units
        new("View Units", AppAction.View, AppResource.Units),
        new("Search Units", AppAction.Search, AppResource.Units),
        new("Create Units", AppAction.Create, AppResource.Units),
        new("Update Units", AppAction.Update, AppResource.Units),
        new("Delete Units", AppAction.Delete, AppResource.Units),

        // Narrations
        new("View Narrations", AppAction.View, AppResource.Narrations),
        new("Search Narrations", AppAction.Search, AppResource.Narrations),
        new("Create Narrations", AppAction.Create, AppResource.Narrations),
        new("Update Narrations", AppAction.Update, AppResource.Narrations),
        new("Delete Narrations", AppAction.Delete, AppResource.Narrations),

        // HRInfo
        new("View HRInfo", AppAction.View, AppResource.HRInfo),
        new("Search HRInfo", AppAction.Search, AppResource.HRInfo),
        new("Create HRInfo", AppAction.Create, AppResource.HRInfo),
        new("Update HRInfo", AppAction.Update, AppResource.HRInfo),
        new("Delete HRInfo", AppAction.Delete, AppResource.HRInfo),
        new("Export HRInfo", AppAction.Export, AppResource.HRInfo),

        // SupplyOrders
        new("View SupplyOrders", AppAction.View, AppResource.SupplyOrders),
        new("Search SupplyOrders", AppAction.Search, AppResource.SupplyOrders),
        new("Create SupplyOrders", AppAction.Create, AppResource.SupplyOrders),
        new("Update SupplyOrders", AppAction.Update, AppResource.SupplyOrders),
        new("Delete SupplyOrders", AppAction.Delete, AppResource.SupplyOrders),
        new("Export SupplyOrders", AppAction.Export, AppResource.SupplyOrders),

        // OpeningBalances
        new("View OpeningBalances", AppAction.View, AppResource.OpeningBalances),
        new("Update OpeningBalances", AppAction.Update, AppResource.OpeningBalances),

        // AccountingPeriods
        new("View AccountingPeriods", AppAction.View, AppResource.AccountingPeriods),
        new("Create AccountingPeriods", AppAction.Create, AppResource.AccountingPeriods),
        new("Approve AccountingPeriods", AppAction.Approve, AppResource.AccountingPeriods),

        // PaymentVouchers
        new("View PaymentVouchers", AppAction.View, AppResource.PaymentVouchers),
        new("Search PaymentVouchers", AppAction.Search, AppResource.PaymentVouchers),
        new("Create PaymentVouchers", AppAction.Create, AppResource.PaymentVouchers),
        new("Update PaymentVouchers", AppAction.Update, AppResource.PaymentVouchers),
        new("Delete PaymentVouchers", AppAction.Delete, AppResource.PaymentVouchers),
        new("Export PaymentVouchers", AppAction.Export, AppResource.PaymentVouchers),

        // ReceiptVouchers
        new("View ReceiptVouchers", AppAction.View, AppResource.ReceiptVouchers),
        new("Search ReceiptVouchers", AppAction.Search, AppResource.ReceiptVouchers),
        new("Create ReceiptVouchers", AppAction.Create, AppResource.ReceiptVouchers),
        new("Update ReceiptVouchers", AppAction.Update, AppResource.ReceiptVouchers),
        new("Delete ReceiptVouchers", AppAction.Delete, AppResource.ReceiptVouchers),
        new("Export ReceiptVouchers", AppAction.Export, AppResource.ReceiptVouchers),

        // JournalVouchers
        new("View JournalVouchers", AppAction.View, AppResource.JournalVouchers),
        new("Search JournalVouchers", AppAction.Search, AppResource.JournalVouchers),
        new("Create JournalVouchers", AppAction.Create, AppResource.JournalVouchers),
        new("Update JournalVouchers", AppAction.Update, AppResource.JournalVouchers),
        new("Delete JournalVouchers", AppAction.Delete, AppResource.JournalVouchers),
        new("Export JournalVouchers", AppAction.Export, AppResource.JournalVouchers),

        // Recurring Vouchers
        new("View RecurringVouchers", AppAction.View, AppResource.RecurringVouchers),
        new("Search RecurringVouchers", AppAction.Search, AppResource.RecurringVouchers),
        new("Create RecurringVouchers", AppAction.Create, AppResource.RecurringVouchers),
        new("Update RecurringVouchers", AppAction.Update, AppResource.RecurringVouchers),
        new("Delete RecurringVouchers", AppAction.Delete, AppResource.RecurringVouchers),
        new("Export RecurringVouchers", AppAction.Export, AppResource.RecurringVouchers),

        // Purchases
        new("View Purchases", AppAction.View, AppResource.Purchases),
        new("Search Purchases", AppAction.Search, AppResource.Purchases),
        new("Create Purchases", AppAction.Create, AppResource.Purchases),
        new("Update Purchases", AppAction.Update, AppResource.Purchases),
        new("Delete Purchases", AppAction.Delete, AppResource.Purchases),
        new("Export Purchases", AppAction.Export, AppResource.Purchases),

        // Sales
        new("View Sales", AppAction.View, AppResource.Sales),
        new("Search Sales", AppAction.Search, AppResource.Sales),
        new("Create Sales", AppAction.Create, AppResource.Sales),
        new("Update Sales", AppAction.Update, AppResource.Sales),
        new("Delete Sales", AppAction.Delete, AppResource.Sales),
        new("Export Sales", AppAction.Export, AppResource.Sales),
        new("Print Sales", AppAction.Print, AppResource.Sales),

        // POSSales
        new("View POSSales", AppAction.View, AppResource.POSSales),
        new("Search POSSales", AppAction.Search, AppResource.POSSales),
        new("Create POSSales", AppAction.Create, AppResource.POSSales),
        new("Update POSSales", AppAction.Update, AppResource.POSSales),
        new("Delete POSSales", AppAction.Delete, AppResource.POSSales),
        new("Export POSSales", AppAction.Export, AppResource.POSSales),
        new("Print POSSales", AppAction.Print, AppResource.POSSales),

        // SaleSupplies
        new("View SaleSupplies", AppAction.View, AppResource.SaleSupplies),
        new("Search SaleSupplies", AppAction.Search, AppResource.SaleSupplies),
        new("Create SaleSupplies", AppAction.Create, AppResource.SaleSupplies),
        new("Update SaleSupplies", AppAction.Update, AppResource.SaleSupplies),
        new("Delete SaleSupplies", AppAction.Delete, AppResource.SaleSupplies),
        new("Export SaleSupplies", AppAction.Export, AppResource.SaleSupplies),

        // PurchaseReturns
        new("View PurchaseReturns", AppAction.View, AppResource.PurchaseReturns),
        new("Search PurchaseReturns", AppAction.Search, AppResource.PurchaseReturns),
        new("Create PurchaseReturns", AppAction.Create, AppResource.PurchaseReturns),
        new("Update PurchaseReturns", AppAction.Update, AppResource.PurchaseReturns),
        new("Delete PurchaseReturns", AppAction.Delete, AppResource.PurchaseReturns),
        new("Export PurchaseReturns", AppAction.Export, AppResource.PurchaseReturns),

        // SaleReturns
        new("View SaleReturns", AppAction.View, AppResource.SaleReturns),
        new("Search SaleReturns", AppAction.Search, AppResource.SaleReturns),
        new("Create SaleReturns", AppAction.Create, AppResource.SaleReturns),
        new("Update SaleReturns", AppAction.Update, AppResource.SaleReturns),
        new("Delete SaleReturns", AppAction.Delete, AppResource.SaleReturns),
        new("Export SaleReturns", AppAction.Export, AppResource.SaleReturns),

        // StockAdjustments
        new("View StockAdjustments", AppAction.View, AppResource.StockAdjustments),
        new("Search StockAdjustments", AppAction.Search, AppResource.StockAdjustments),
        new("Create StockAdjustments", AppAction.Create, AppResource.StockAdjustments),
        new("Update StockAdjustments", AppAction.Update, AppResource.StockAdjustments),
        new("Delete StockAdjustments", AppAction.Delete, AppResource.StockAdjustments),
        new("Export StockAdjustments", AppAction.Export, AppResource.StockAdjustments),

        // BankAccounts
        new("View BankAccounts", AppAction.View, AppResource.BankAccounts),
        new("Search BankAccounts", AppAction.Search, AppResource.BankAccounts),
        new("Create BankAccounts", AppAction.Create, AppResource.BankAccounts),
        new("Update BankAccounts", AppAction.Update, AppResource.BankAccounts),
        new("Delete BankAccounts", AppAction.Delete, AppResource.BankAccounts),
        new("Export BankAccounts", AppAction.Export, AppResource.BankAccounts),

        // BankReconciliations
        new("View BankReconciliations", AppAction.View, AppResource.BankReconciliations),
        new("Search BankReconciliations", AppAction.Search, AppResource.BankReconciliations),
        new("Create BankReconciliations", AppAction.Create, AppResource.BankReconciliations),
        new("Update BankReconciliations", AppAction.Update, AppResource.BankReconciliations),
        new("Delete BankReconciliations", AppAction.Delete, AppResource.BankReconciliations),
        new("Export BankReconciliations", AppAction.Export, AppResource.BankReconciliations),

        // Payrolls
        new("View Payrolls", AppAction.View, AppResource.Payrolls),
        new("Search Payrolls", AppAction.Search, AppResource.Payrolls),
        new("Create Payrolls", AppAction.Create, AppResource.Payrolls),
        new("Update Payrolls", AppAction.Update, AppResource.Payrolls),
        new("Delete Payrolls", AppAction.Delete, AppResource.Payrolls),
        new("Export Payrolls", AppAction.Export, AppResource.Payrolls),

        // Payroll Components
        new("View Payroll Components", AppAction.View, AppResource.PayrollComponents),
        new("Create Payroll Components", AppAction.Create, AppResource.PayrollComponents),
        new("Update Payroll Components", AppAction.Update, AppResource.PayrollComponents),
        new("Delete Payroll Components", AppAction.Delete, AppResource.PayrollComponents),

        // Salary Structures
        new("View Salary Structures", AppAction.View, AppResource.SalaryStructures),
        new("Create Salary Structures", AppAction.Create, AppResource.SalaryStructures),
        new("Update Salary Structures", AppAction.Update, AppResource.SalaryStructures),
        new("Delete Salary Structures", AppAction.Delete, AppResource.SalaryStructures),

        // Employee Loans & Advances
        new("View Employee Loans", AppAction.View, AppResource.EmployeeLoans),
        new("Create Employee Loans", AppAction.Create, AppResource.EmployeeLoans),
        new("Update Employee Loans", AppAction.Update, AppResource.EmployeeLoans),
        new("Delete Employee Loans", AppAction.Delete, AppResource.EmployeeLoans),
        new("Approve Employee Loans", AppAction.Approve, AppResource.EmployeeLoans),

        // Payroll Runs
        new("View Payroll Runs", AppAction.View, AppResource.PayrollRuns),
        new("Create Payroll Runs", AppAction.Create, AppResource.PayrollRuns),
        new("Update Payroll Runs", AppAction.Update, AppResource.PayrollRuns),
        new("Delete Payroll Runs", AppAction.Delete, AppResource.PayrollRuns),
        new("Approve Payroll Runs", AppAction.Approve, AppResource.PayrollRuns),
        new("Export Payroll Runs", AppAction.Export, AppResource.PayrollRuns),
        new("Print Payroll Runs", AppAction.Print, AppResource.PayrollRuns),

        // Payroll Disbursements
        new("View Payroll Disbursements", AppAction.View, AppResource.PayrollDisbursements),
        new("Create Payroll Disbursements", AppAction.Create, AppResource.PayrollDisbursements),
        new("Delete Payroll Disbursements", AppAction.Delete, AppResource.PayrollDisbursements),
        new("Export Payroll Disbursements", AppAction.Export, AppResource.PayrollDisbursements),

        // KotOrders
        new("View KotOrders", AppAction.View, AppResource.KotOrders),
        new("Create KotOrders", AppAction.Create, AppResource.KotOrders),
        new("Update KotOrders", AppAction.Update, AppResource.KotOrders),
        new("Delete KotOrders", AppAction.Delete, AppResource.KotOrders),

        // DiningTables
        new("View DiningTables", AppAction.View, AppResource.DiningTables),
        new("Create DiningTables", AppAction.Create, AppResource.DiningTables),
        new("Update DiningTables", AppAction.Update, AppResource.DiningTables),
        new("Delete DiningTables", AppAction.Delete, AppResource.DiningTables),

        // PrepStations
        new("View PrepStations", AppAction.View, AppResource.PrepStations),
        new("Create PrepStations", AppAction.Create, AppResource.PrepStations),
        new("Update PrepStations", AppAction.Update, AppResource.PrepStations),
        new("Delete PrepStations", AppAction.Delete, AppResource.PrepStations),

        // Brands
        new("View Brands", AppAction.View, AppResource.Brands),
        new("Search Brands", AppAction.Search, AppResource.Brands),
        new("Create Brands", AppAction.Create, AppResource.Brands),
        new("Update Brands", AppAction.Update, AppResource.Brands),
        new("Delete Brands", AppAction.Delete, AppResource.Brands),

        // RepairJobs
        new("View RepairJobs", AppAction.View, AppResource.RepairJobs),
        new("Search RepairJobs", AppAction.Search, AppResource.RepairJobs),
        new("Create RepairJobs", AppAction.Create, AppResource.RepairJobs),
        new("Update RepairJobs", AppAction.Update, AppResource.RepairJobs),
        new("Delete RepairJobs", AppAction.Delete, AppResource.RepairJobs),

        // ImeiStock
        new("View ImeiStock", AppAction.View, AppResource.ImeiStock),
        new("Search ImeiStock", AppAction.Search, AppResource.ImeiStock),
        new("Export ImeiStock", AppAction.Export, AppResource.ImeiStock),

        // WarrantyLookup
        new("View WarrantyLookup", AppAction.View, AppResource.WarrantyLookup),

        // BillOfMaterials
        new("View Bill of Materials", AppAction.View, AppResource.BillOfMaterials),
        new("Search Bill of Materials", AppAction.Search, AppResource.BillOfMaterials),
        new("Create Bill of Materials", AppAction.Create, AppResource.BillOfMaterials),
        new("Update Bill of Materials", AppAction.Update, AppResource.BillOfMaterials),
        new("Delete Bill of Materials", AppAction.Delete, AppResource.BillOfMaterials),
        new("Export Bill of Materials", AppAction.Export, AppResource.BillOfMaterials),

        // Manufacturing
        new("View Manufacturing Vouchers", AppAction.View, AppResource.Manufacturing),
        new("Search Manufacturing Vouchers", AppAction.Search, AppResource.Manufacturing),
        new("Create Manufacturing Vouchers", AppAction.Create, AppResource.Manufacturing),
        new("Update Manufacturing Vouchers", AppAction.Update, AppResource.Manufacturing),
        new("Delete Manufacturing Vouchers", AppAction.Delete, AppResource.Manufacturing),
        new("Export Manufacturing Vouchers", AppAction.Export, AppResource.Manufacturing),
        new("Print Manufacturing Vouchers", AppAction.Print, AppResource.Manufacturing),

        // Sale Orders
        new("View Sale Orders", AppAction.View, AppResource.SaleOrders),
        new("Search Sale Orders", AppAction.Search, AppResource.SaleOrders),
        new("Create Sale Orders", AppAction.Create, AppResource.SaleOrders),
        new("Update Sale Orders", AppAction.Update, AppResource.SaleOrders),
        new("Delete Sale Orders", AppAction.Delete, AppResource.SaleOrders),
        new("Approve Sale Orders", AppAction.Approve, AppResource.SaleOrders),
        new("Export Sale Orders", AppAction.Export, AppResource.SaleOrders),
        new("Print Sale Orders", AppAction.Print, AppResource.SaleOrders),

        // Purchase Orders
        new("View Purchase Orders", AppAction.View, AppResource.PurchaseOrders),
        new("Search Purchase Orders", AppAction.Search, AppResource.PurchaseOrders),
        new("Create Purchase Orders", AppAction.Create, AppResource.PurchaseOrders),
        new("Update Purchase Orders", AppAction.Update, AppResource.PurchaseOrders),
        new("Delete Purchase Orders", AppAction.Delete, AppResource.PurchaseOrders),
        new("Approve Purchase Orders", AppAction.Approve, AppResource.PurchaseOrders),
        new("Export Purchase Orders", AppAction.Export, AppResource.PurchaseOrders),
        new("Print Purchase Orders", AppAction.Print, AppResource.PurchaseOrders),

        // Job Orders
        new("View Job Orders", AppAction.View, AppResource.JobOrders),
        new("Search Job Orders", AppAction.Search, AppResource.JobOrders),
        new("Create Job Orders", AppAction.Create, AppResource.JobOrders),
        new("Update Job Orders", AppAction.Update, AppResource.JobOrders),
        new("Delete Job Orders", AppAction.Delete, AppResource.JobOrders),
        new("Approve Job Orders", AppAction.Approve, AppResource.JobOrders),
        new("Export Job Orders", AppAction.Export, AppResource.JobOrders),
        new("Print Job Orders", AppAction.Print, AppResource.JobOrders)
    };

    public static IReadOnlyList<AppPermission> Admin { get; } = new ReadOnlyCollection<AppPermission>(_all);
    public static IReadOnlyList<AppPermission> Basic { get; } = new ReadOnlyCollection<AppPermission>(_all.Where(p => p.IsBasic).ToArray());

    public static IReadOnlyList<AppPermission> Cashier { get; } = new ReadOnlyCollection<AppPermission>(_all.Where(p =>
        p.Resource == AppResource.Dashboard ||
        p.Resource == AppResource.Sales ||
        p.Resource == AppResource.POSSales ||
        p.Resource == AppResource.Customers ||
        p.Resource == AppResource.KotOrders ||
        p.Resource == AppResource.DiningTables
    ).ToArray());

    public static IReadOnlyList<AppPermission> InventoryManager { get; } = new ReadOnlyCollection<AppPermission>(_all.Where(p =>
        p.Resource == AppResource.Dashboard ||
        p.Resource == AppResource.InventoryItems ||
        p.Resource == AppResource.ItemCategories ||
        p.Resource == AppResource.Units ||
        p.Resource == AppResource.Purchases ||
        p.Resource == AppResource.PurchaseOrders ||
        p.Resource == AppResource.SaleOrders ||
        p.Resource == AppResource.JobOrders ||
        p.Resource == AppResource.PurchaseReturns ||
        p.Resource == AppResource.StockAdjustments ||
        p.Resource == AppResource.BillOfMaterials ||
        p.Resource == AppResource.Manufacturing ||
        p.Resource == AppResource.Vendors
    ).ToArray());

    public static IReadOnlyList<AppPermission> Accountant { get; } = new ReadOnlyCollection<AppPermission>(_all.Where(p =>
        p.Resource == AppResource.Dashboard ||
        p.Resource == AppResource.ChartOfAccounts ||
        p.Resource == AppResource.DetailAccounts ||
        p.Resource == AppResource.Customers ||
        p.Resource == AppResource.CustomerCategories ||
        p.Resource == AppResource.Vendors ||
        p.Resource == AppResource.PaymentVouchers ||
        p.Resource == AppResource.ReceiptVouchers ||
        p.Resource == AppResource.JournalVouchers ||
        p.Resource == AppResource.RecurringVouchers ||
        p.Resource == AppResource.BankAccounts ||
        p.Resource == AppResource.BankReconciliations ||
        p.Resource == AppResource.OpeningBalances ||
        (p.Resource == AppResource.AccountingPeriods && p.Action != AppAction.Approve) ||
        p.Resource == AppResource.AccountStatement ||
        p.Resource == AppResource.AccountStatementWithDue ||
        p.Resource == AppResource.AccountBalance ||
        p.Resource == AppResource.TrialBalance ||
        p.Resource == AppResource.StockBalance ||
        p.Resource == AppResource.StockLedger ||
        p.Resource == AppResource.IncomeSummary ||
        p.Resource == AppResource.ProfitByCustomer ||
        p.Resource == AppResource.ProfitByItem ||
        p.Resource == AppResource.SaleSummary ||
        p.Resource == AppResource.PurchaseSummary ||
        p.Resource == AppResource.BalanceSheet ||
        p.Resource == AppResource.CustomerBill ||
        p.Resource == AppResource.VendorBill ||
        p.Resource == AppResource.PurchaseSupplyComparison ||
        p.Resource == AppResource.CustomerBalanceRecovery ||
        p.Resource == AppResource.EnvelopeReport ||
        p.Resource == AppResource.BarcodeReport ||
        p.Resource == AppResource.ShipmentLabelReport ||
        p.Resource == AppResource.MiscReports ||
        p.Resource == AppResource.PayrollRuns ||
        p.Resource == AppResource.PayrollDisbursements ||
        p.Resource == AppResource.EmployeeLoans
    ).ToArray());

    public static IReadOnlyList<AppPermission> PayrollManager { get; } = new ReadOnlyCollection<AppPermission>(_all.Where(p =>
        p.Resource == AppResource.Dashboard ||
        p.Resource == AppResource.HRInfo ||
        p.Resource == AppResource.Payrolls ||
        p.Resource == AppResource.PayrollComponents ||
        p.Resource == AppResource.SalaryStructures ||
        p.Resource == AppResource.EmployeeLoans ||
        p.Resource == AppResource.PayrollRuns ||
        p.Resource == AppResource.PayrollDisbursements
    ).ToArray());
}

public record AppPermission(string Description, string Action, string Resource, bool IsBasic = false)
{
    public string Name => NameFor(Action, Resource);
    public static string NameFor(string action, string resource) => $"Permissions.{resource}.{action}";
}
