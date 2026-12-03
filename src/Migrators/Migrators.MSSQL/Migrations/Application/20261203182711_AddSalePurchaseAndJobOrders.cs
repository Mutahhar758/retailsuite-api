using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migrators.MSSQL.Migrations.Application
{
    /// <inheritdoc />
    public partial class AddSalePurchaseAndJobOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "job_order_v_no",
                table: "SaleMaster",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sale_order_v_no",
                table: "SaleMaster",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "job_order_v_no",
                table: "PurchaseMaster",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "purchase_order_v_no",
                table: "PurchaseMaster",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "JobOrder",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tenant_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    v_date = table.Column<DateOnly>(type: "date", nullable: false),
                    v_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    v_type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    title = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    customer_account_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    sale_order_v_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    assigned_to_hr_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: true),
                    target_delivery_date = table.Column<DateOnly>(type: "date", nullable: true),
                    actual_delivery_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    current_stage = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    progress_percent = table.Column<int>(type: "int", nullable: false),
                    approved_by = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    approved_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_on = table.Column<DateTime>(type: "datetime2", nullable: false),
                    last_modified_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_job_order_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_job_order_chart_of_account_customer_account_id_tenant_id",
                        columns: x => new { x.customer_account_id, x.tenant_id },
                        principalTable: "ChartOfAccount",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_order_hr_info_assigned_to_hr_id_tenant_id",
                        columns: x => new { x.assigned_to_hr_id, x.tenant_id },
                        principalTable: "HRInfo",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrderMaster",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tenant_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    v_date = table.Column<DateOnly>(type: "date", nullable: false),
                    v_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    v_type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    account_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    expected_date = table.Column<DateOnly>(type: "date", nullable: true),
                    reference_no = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    job_order_v_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    descr = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    narration_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    discount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    net_amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    advance_amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    advance_voucher_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    approved_by = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    approved_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_on = table.Column<DateTime>(type: "datetime2", nullable: false),
                    last_modified_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_purchase_order_master_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_purchase_order_master_chart_of_account_account_id_tenant_id",
                        columns: x => new { x.account_id, x.tenant_id },
                        principalTable: "ChartOfAccount",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_order_master_narration_narration_id_tenant_id",
                        columns: x => new { x.narration_id, x.tenant_id },
                        principalTable: "Narration",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SaleOrderMaster",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tenant_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    v_date = table.Column<DateOnly>(type: "date", nullable: false),
                    v_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    v_type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    account_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    expected_delivery_date = table.Column<DateOnly>(type: "date", nullable: true),
                    reference_no = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    descr = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    narration_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    discount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    net_amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    advance_amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    advance_voucher_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    approved_by = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    approved_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_on = table.Column<DateTime>(type: "datetime2", nullable: false),
                    last_modified_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_sale_order_master_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_sale_order_master_chart_of_account_account_id_tenant_id",
                        columns: x => new { x.account_id, x.tenant_id },
                        principalTable: "ChartOfAccount",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_order_master_narration_narration_id_tenant_id",
                        columns: x => new { x.narration_id, x.tenant_id },
                        principalTable: "Narration",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JobOrderExpense",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tenant_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    job_order_id = table.Column<int>(type: "int", nullable: false),
                    seq = table.Column<int>(type: "int", nullable: false),
                    title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    expense_account_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    voucher_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_on = table.Column<DateTime>(type: "datetime2", nullable: false),
                    last_modified_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_job_order_expense_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_job_order_expense_chart_of_account_expense_account_id_tenant_id",
                        columns: x => new { x.expense_account_id, x.tenant_id },
                        principalTable: "ChartOfAccount",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_order_expense_job_order_job_order_id_tenant_id",
                        columns: x => new { x.job_order_id, x.tenant_id },
                        principalTable: "JobOrder",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobOrderItem",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tenant_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    job_order_id = table.Column<int>(type: "int", nullable: false),
                    v_type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    seq = table.Column<int>(type: "int", nullable: false),
                    item_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    unit_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    ordered_qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    procured_qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    received_qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    delivered_qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    sale_rate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    estimated_cost_rate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_on = table.Column<DateTime>(type: "datetime2", nullable: false),
                    last_modified_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_job_order_item_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_job_order_item_item_detail_item_id_tenant_id",
                        columns: x => new { x.item_id, x.tenant_id },
                        principalTable: "ItemDetail",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_order_item_job_order_job_order_id_tenant_id",
                        columns: x => new { x.job_order_id, x.tenant_id },
                        principalTable: "JobOrder",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_order_item_units_unit_id_tenant_id",
                        columns: x => new { x.unit_id, x.tenant_id },
                        principalTable: "Units",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JobOrderProgressLog",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tenant_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    job_order_id = table.Column<int>(type: "int", nullable: false),
                    log_date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    stage = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    progress_percent = table.Column<int>(type: "int", nullable: false),
                    event_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    linked_v_type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    linked_v_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    logged_by = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    created_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_on = table.Column<DateTime>(type: "datetime2", nullable: false),
                    last_modified_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_job_order_progress_log_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_job_order_progress_log_job_order_job_order_id_tenant_id",
                        columns: x => new { x.job_order_id, x.tenant_id },
                        principalTable: "JobOrder",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrderDetail",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tenant_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    purchase_order_master_id = table.Column<int>(type: "int", nullable: false),
                    v_type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    seq = table.Column<int>(type: "int", nullable: false),
                    item_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    unit_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    qty_in_pack = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    packing = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    received_qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    rate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    add_less = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    sec_unit_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    sec_qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    sec_rate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_on = table.Column<DateTime>(type: "datetime2", nullable: false),
                    last_modified_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_purchase_order_detail_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_purchase_order_detail_item_detail_item_id_tenant_id",
                        columns: x => new { x.item_id, x.tenant_id },
                        principalTable: "ItemDetail",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_order_detail_purchase_order_master_purchase_order_master_id_tenant_id",
                        columns: x => new { x.purchase_order_master_id, x.tenant_id },
                        principalTable: "PurchaseOrderMaster",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_purchase_order_detail_units_sec_unit_id_tenant_id",
                        columns: x => new { x.sec_unit_id, x.tenant_id },
                        principalTable: "Units",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_order_detail_units_unit_id_tenant_id",
                        columns: x => new { x.unit_id, x.tenant_id },
                        principalTable: "Units",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SaleOrderDetail",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tenant_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    sale_order_master_id = table.Column<int>(type: "int", nullable: false),
                    v_type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    seq = table.Column<int>(type: "int", nullable: false),
                    item_id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    unit_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    qty_in_pack = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    packing = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    fulfilled_qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    gross_rate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    discount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    carriage = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    amount = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    sec_unit_id = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    sec_qty = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    sec_rate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_on = table.Column<DateTime>(type: "datetime2", nullable: false),
                    last_modified_by = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_sale_order_detail_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_sale_order_detail_item_detail_item_id_tenant_id",
                        columns: x => new { x.item_id, x.tenant_id },
                        principalTable: "ItemDetail",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_order_detail_sale_order_master_sale_order_master_id_tenant_id",
                        columns: x => new { x.sale_order_master_id, x.tenant_id },
                        principalTable: "SaleOrderMaster",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_sale_order_detail_units_sec_unit_id_tenant_id",
                        columns: x => new { x.sec_unit_id, x.tenant_id },
                        principalTable: "Units",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_order_detail_units_unit_id_tenant_id",
                        columns: x => new { x.unit_id, x.tenant_id },
                        principalTable: "Units",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_sale_master_job_order_v_no",
                table: "SaleMaster",
                column: "job_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_sale_master_sale_order_v_no",
                table: "SaleMaster",
                column: "sale_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_master_job_order_v_no",
                table: "PurchaseMaster",
                column: "job_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_master_purchase_order_v_no",
                table: "PurchaseMaster",
                column: "purchase_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_assigned_to_hr_id_tenant_id",
                table: "JobOrder",
                columns: new[] { "assigned_to_hr_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_customer_account_id_tenant_id",
                table: "JobOrder",
                columns: new[] { "customer_account_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_sale_order_v_no",
                table: "JobOrder",
                column: "sale_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_v_type_v_no",
                table: "JobOrder",
                columns: new[] { "v_type", "v_no", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_expense_expense_account_id_tenant_id",
                table: "JobOrderExpense",
                columns: new[] { "expense_account_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_expense_job_order_id",
                table: "JobOrderExpense",
                column: "job_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_expense_job_order_id_tenant_id",
                table: "JobOrderExpense",
                columns: new[] { "job_order_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_item_item_id_tenant_id",
                table: "JobOrderItem",
                columns: new[] { "item_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_item_job_order_id_tenant_id",
                table: "JobOrderItem",
                columns: new[] { "job_order_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_item_unit_id_tenant_id",
                table: "JobOrderItem",
                columns: new[] { "unit_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_item_v_type_v_no_seq",
                table: "JobOrderItem",
                columns: new[] { "v_type", "v_no", "seq", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_progress_log_job_order_id",
                table: "JobOrderProgressLog",
                column: "job_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_progress_log_job_order_id_tenant_id",
                table: "JobOrderProgressLog",
                columns: new[] { "job_order_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_detail_item_id_tenant_id",
                table: "PurchaseOrderDetail",
                columns: new[] { "item_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_detail_purchase_order_master_id_tenant_id",
                table: "PurchaseOrderDetail",
                columns: new[] { "purchase_order_master_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_detail_sec_unit_id_tenant_id",
                table: "PurchaseOrderDetail",
                columns: new[] { "sec_unit_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_detail_unit_id_tenant_id",
                table: "PurchaseOrderDetail",
                columns: new[] { "unit_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_detail_v_type_v_no_seq",
                table: "PurchaseOrderDetail",
                columns: new[] { "v_type", "v_no", "seq", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_master_account_id_tenant_id",
                table: "PurchaseOrderMaster",
                columns: new[] { "account_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_master_job_order_v_no",
                table: "PurchaseOrderMaster",
                column: "job_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_master_narration_id_tenant_id",
                table: "PurchaseOrderMaster",
                columns: new[] { "narration_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_master_v_type_v_no",
                table: "PurchaseOrderMaster",
                columns: new[] { "v_type", "v_no", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_detail_item_id_tenant_id",
                table: "SaleOrderDetail",
                columns: new[] { "item_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_detail_sale_order_master_id_tenant_id",
                table: "SaleOrderDetail",
                columns: new[] { "sale_order_master_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_detail_sec_unit_id_tenant_id",
                table: "SaleOrderDetail",
                columns: new[] { "sec_unit_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_detail_unit_id_tenant_id",
                table: "SaleOrderDetail",
                columns: new[] { "unit_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_detail_v_type_v_no_seq",
                table: "SaleOrderDetail",
                columns: new[] { "v_type", "v_no", "seq", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_master_account_id_tenant_id",
                table: "SaleOrderMaster",
                columns: new[] { "account_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_master_narration_id_tenant_id",
                table: "SaleOrderMaster",
                columns: new[] { "narration_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_master_v_type_v_no",
                table: "SaleOrderMaster",
                columns: new[] { "v_type", "v_no", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobOrderExpense");

            migrationBuilder.DropTable(
                name: "JobOrderItem");

            migrationBuilder.DropTable(
                name: "JobOrderProgressLog");

            migrationBuilder.DropTable(
                name: "PurchaseOrderDetail");

            migrationBuilder.DropTable(
                name: "SaleOrderDetail");

            migrationBuilder.DropTable(
                name: "JobOrder");

            migrationBuilder.DropTable(
                name: "PurchaseOrderMaster");

            migrationBuilder.DropTable(
                name: "SaleOrderMaster");

            migrationBuilder.DropIndex(
                name: "ix_sale_master_job_order_v_no",
                table: "SaleMaster");

            migrationBuilder.DropIndex(
                name: "ix_sale_master_sale_order_v_no",
                table: "SaleMaster");

            migrationBuilder.DropIndex(
                name: "ix_purchase_master_job_order_v_no",
                table: "PurchaseMaster");

            migrationBuilder.DropIndex(
                name: "ix_purchase_master_purchase_order_v_no",
                table: "PurchaseMaster");

            migrationBuilder.DropColumn(
                name: "job_order_v_no",
                table: "SaleMaster");

            migrationBuilder.DropColumn(
                name: "sale_order_v_no",
                table: "SaleMaster");

            migrationBuilder.DropColumn(
                name: "job_order_v_no",
                table: "PurchaseMaster");

            migrationBuilder.DropColumn(
                name: "purchase_order_v_no",
                table: "PurchaseMaster");
        }
    }
}
