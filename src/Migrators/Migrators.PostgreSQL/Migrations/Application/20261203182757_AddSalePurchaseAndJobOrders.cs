using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Migrators.PostgreSQL.Migrations.Application
{
    /// <inheritdoc />
    public partial class AddSalePurchaseAndJobOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "job_order_v_no",
                schema: "public",
                table: "SaleMaster",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sale_order_v_no",
                schema: "public",
                table: "SaleMaster",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "job_order_v_no",
                schema: "public",
                table: "PurchaseMaster",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "purchase_order_v_no",
                schema: "public",
                table: "PurchaseMaster",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "JobOrder",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenant_id = table.Column<string>(type: "text", nullable: false),
                    v_date = table.Column<DateOnly>(type: "date", nullable: false),
                    v_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    v_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    title = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    customer_account_id = table.Column<string>(type: "text", nullable: true),
                    sale_order_v_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    assigned_to_hr_id = table.Column<string>(type: "text", nullable: true),
                    priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: true),
                    target_delivery_date = table.Column<DateOnly>(type: "date", nullable: true),
                    actual_delivery_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    current_stage = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    progress_percent = table.Column<int>(type: "integer", nullable: false),
                    approved_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    approved_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    remarks = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    last_modified_by = table.Column<string>(type: "text", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_job_order_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_job_order_chart_of_account_customer_account_id_tenant_id",
                        columns: x => new { x.customer_account_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "ChartOfAccount",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_order_hr_info_assigned_to_hr_id_tenant_id",
                        columns: x => new { x.assigned_to_hr_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "HRInfo",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrderMaster",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenant_id = table.Column<string>(type: "text", nullable: false),
                    v_date = table.Column<DateOnly>(type: "date", nullable: false),
                    v_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    v_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    account_id = table.Column<string>(type: "text", nullable: true),
                    expected_date = table.Column<DateOnly>(type: "date", nullable: true),
                    reference_no = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    job_order_v_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    descr = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    narration_id = table.Column<string>(type: "text", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    discount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    net_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    advance_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    advance_voucher_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    approved_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    approved_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    remarks = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    last_modified_by = table.Column<string>(type: "text", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_purchase_order_master_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_purchase_order_master_chart_of_account_account_id_tenant_id",
                        columns: x => new { x.account_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "ChartOfAccount",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_order_master_narration_narration_id_tenant_id",
                        columns: x => new { x.narration_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "Narration",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SaleOrderMaster",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenant_id = table.Column<string>(type: "text", nullable: false),
                    v_date = table.Column<DateOnly>(type: "date", nullable: false),
                    v_time = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    v_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    account_id = table.Column<string>(type: "text", nullable: true),
                    expected_delivery_date = table.Column<DateOnly>(type: "date", nullable: true),
                    reference_no = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    descr = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    narration_id = table.Column<string>(type: "text", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    discount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    net_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    advance_amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    advance_voucher_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    approved_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    approved_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    remarks = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    last_modified_by = table.Column<string>(type: "text", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_sale_order_master_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_sale_order_master_chart_of_account_account_id_tenant_id",
                        columns: x => new { x.account_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "ChartOfAccount",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_order_master_narration_narration_id_tenant_id",
                        columns: x => new { x.narration_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "Narration",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JobOrderExpense",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenant_id = table.Column<string>(type: "text", nullable: false),
                    job_order_id = table.Column<int>(type: "integer", nullable: false),
                    seq = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    expense_account_id = table.Column<string>(type: "text", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    voucher_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    last_modified_by = table.Column<string>(type: "text", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_job_order_expense_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_job_order_expense_chart_of_account_expense_account_id_tenant_id",
                        columns: x => new { x.expense_account_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "ChartOfAccount",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_order_expense_job_order_job_order_id_tenant_id",
                        columns: x => new { x.job_order_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "JobOrder",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobOrderItem",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenant_id = table.Column<string>(type: "text", nullable: false),
                    job_order_id = table.Column<int>(type: "integer", nullable: false),
                    v_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    seq = table.Column<int>(type: "integer", nullable: false),
                    item_id = table.Column<string>(type: "text", nullable: false),
                    unit_id = table.Column<string>(type: "text", nullable: true),
                    ordered_qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    procured_qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    received_qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    delivered_qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    sale_rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    estimated_cost_rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    last_modified_by = table.Column<string>(type: "text", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_job_order_item_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_job_order_item_item_detail_item_id_tenant_id",
                        columns: x => new { x.item_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "ItemDetail",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_job_order_item_job_order_job_order_id_tenant_id",
                        columns: x => new { x.job_order_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "JobOrder",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_job_order_item_units_unit_id_tenant_id",
                        columns: x => new { x.unit_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "Units",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JobOrderProgressLog",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenant_id = table.Column<string>(type: "text", nullable: false),
                    job_order_id = table.Column<int>(type: "integer", nullable: false),
                    log_date = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    stage = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    progress_percent = table.Column<int>(type: "integer", nullable: false),
                    event_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    linked_v_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    linked_v_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    remarks = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    logged_by = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    last_modified_by = table.Column<string>(type: "text", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_job_order_progress_log_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_job_order_progress_log_job_order_job_order_id_tenant_id",
                        columns: x => new { x.job_order_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "JobOrder",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrderDetail",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenant_id = table.Column<string>(type: "text", nullable: false),
                    purchase_order_master_id = table.Column<int>(type: "integer", nullable: false),
                    v_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    seq = table.Column<int>(type: "integer", nullable: false),
                    item_id = table.Column<string>(type: "text", nullable: false),
                    unit_id = table.Column<string>(type: "text", nullable: true),
                    qty_in_pack = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    packing = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    received_qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    add_less = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    sec_unit_id = table.Column<string>(type: "text", nullable: true),
                    sec_qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    sec_rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    last_modified_by = table.Column<string>(type: "text", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_purchase_order_detail_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_purchase_order_detail_item_detail_item_id_tenant_id",
                        columns: x => new { x.item_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "ItemDetail",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_order_detail_purchase_order_master_purchase_order_mast",
                        columns: x => new { x.purchase_order_master_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "PurchaseOrderMaster",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_purchase_order_detail_units_sec_unit_id_tenant_id",
                        columns: x => new { x.sec_unit_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "Units",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_purchase_order_detail_units_unit_id_tenant_id",
                        columns: x => new { x.unit_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "Units",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SaleOrderDetail",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tenant_id = table.Column<string>(type: "text", nullable: false),
                    sale_order_master_id = table.Column<int>(type: "integer", nullable: false),
                    v_type = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    v_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    seq = table.Column<int>(type: "integer", nullable: false),
                    item_id = table.Column<string>(type: "text", nullable: false),
                    unit_id = table.Column<string>(type: "text", nullable: true),
                    qty_in_pack = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    packing = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    fulfilled_qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    gross_rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    discount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    carriage = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    sec_unit_id = table.Column<string>(type: "text", nullable: true),
                    sec_qty = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    sec_rate = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: false),
                    created_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    last_modified_by = table.Column<string>(type: "text", nullable: false),
                    last_modified_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_on = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    deleted_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("ak_sale_order_detail_id_tenant_id", x => new { x.id, x.tenant_id });
                    table.ForeignKey(
                        name: "fk_sale_order_detail_item_detail_item_id_tenant_id",
                        columns: x => new { x.item_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "ItemDetail",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_order_detail_sale_order_master_sale_order_master_id_tenant",
                        columns: x => new { x.sale_order_master_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "SaleOrderMaster",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_sale_order_detail_units_sec_unit_id_tenant_id",
                        columns: x => new { x.sec_unit_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "Units",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_order_detail_units_unit_id_tenant_id",
                        columns: x => new { x.unit_id, x.tenant_id },
                        principalSchema: "public",
                        principalTable: "Units",
                        principalColumns: new[] { "id", "tenant_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_sale_master_job_order_v_no",
                schema: "public",
                table: "SaleMaster",
                column: "job_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_sale_master_sale_order_v_no",
                schema: "public",
                table: "SaleMaster",
                column: "sale_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_master_job_order_v_no",
                schema: "public",
                table: "PurchaseMaster",
                column: "job_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_master_purchase_order_v_no",
                schema: "public",
                table: "PurchaseMaster",
                column: "purchase_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_assigned_to_hr_id_tenant_id",
                schema: "public",
                table: "JobOrder",
                columns: new[] { "assigned_to_hr_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_customer_account_id_tenant_id",
                schema: "public",
                table: "JobOrder",
                columns: new[] { "customer_account_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_sale_order_v_no",
                schema: "public",
                table: "JobOrder",
                column: "sale_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_v_type_v_no",
                schema: "public",
                table: "JobOrder",
                columns: new[] { "v_type", "v_no", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_expense_expense_account_id_tenant_id",
                schema: "public",
                table: "JobOrderExpense",
                columns: new[] { "expense_account_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_expense_job_order_id",
                schema: "public",
                table: "JobOrderExpense",
                column: "job_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_expense_job_order_id_tenant_id",
                schema: "public",
                table: "JobOrderExpense",
                columns: new[] { "job_order_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_item_item_id_tenant_id",
                schema: "public",
                table: "JobOrderItem",
                columns: new[] { "item_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_item_job_order_id_tenant_id",
                schema: "public",
                table: "JobOrderItem",
                columns: new[] { "job_order_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_item_unit_id_tenant_id",
                schema: "public",
                table: "JobOrderItem",
                columns: new[] { "unit_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_job_order_item_v_type_v_no_seq",
                schema: "public",
                table: "JobOrderItem",
                columns: new[] { "v_type", "v_no", "seq", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_progress_log_job_order_id",
                schema: "public",
                table: "JobOrderProgressLog",
                column: "job_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_job_order_progress_log_job_order_id_tenant_id",
                schema: "public",
                table: "JobOrderProgressLog",
                columns: new[] { "job_order_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_detail_item_id_tenant_id",
                schema: "public",
                table: "PurchaseOrderDetail",
                columns: new[] { "item_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_detail_purchase_order_master_id_tenant_id",
                schema: "public",
                table: "PurchaseOrderDetail",
                columns: new[] { "purchase_order_master_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_detail_sec_unit_id_tenant_id",
                schema: "public",
                table: "PurchaseOrderDetail",
                columns: new[] { "sec_unit_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_detail_unit_id_tenant_id",
                schema: "public",
                table: "PurchaseOrderDetail",
                columns: new[] { "unit_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_detail_v_type_v_no_seq",
                schema: "public",
                table: "PurchaseOrderDetail",
                columns: new[] { "v_type", "v_no", "seq", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_master_account_id_tenant_id",
                schema: "public",
                table: "PurchaseOrderMaster",
                columns: new[] { "account_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_master_job_order_v_no",
                schema: "public",
                table: "PurchaseOrderMaster",
                column: "job_order_v_no");

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_master_narration_id_tenant_id",
                schema: "public",
                table: "PurchaseOrderMaster",
                columns: new[] { "narration_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_purchase_order_master_v_type_v_no",
                schema: "public",
                table: "PurchaseOrderMaster",
                columns: new[] { "v_type", "v_no", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_detail_item_id_tenant_id",
                schema: "public",
                table: "SaleOrderDetail",
                columns: new[] { "item_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_detail_sale_order_master_id_tenant_id",
                schema: "public",
                table: "SaleOrderDetail",
                columns: new[] { "sale_order_master_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_detail_sec_unit_id_tenant_id",
                schema: "public",
                table: "SaleOrderDetail",
                columns: new[] { "sec_unit_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_detail_unit_id_tenant_id",
                schema: "public",
                table: "SaleOrderDetail",
                columns: new[] { "unit_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_detail_v_type_v_no_seq",
                schema: "public",
                table: "SaleOrderDetail",
                columns: new[] { "v_type", "v_no", "seq", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_master_account_id_tenant_id",
                schema: "public",
                table: "SaleOrderMaster",
                columns: new[] { "account_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_master_narration_id_tenant_id",
                schema: "public",
                table: "SaleOrderMaster",
                columns: new[] { "narration_id", "tenant_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_order_master_v_type_v_no",
                schema: "public",
                table: "SaleOrderMaster",
                columns: new[] { "v_type", "v_no", "tenant_id" },
                unique: true,
                filter: "deleted_on IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobOrderExpense",
                schema: "public");

            migrationBuilder.DropTable(
                name: "JobOrderItem",
                schema: "public");

            migrationBuilder.DropTable(
                name: "JobOrderProgressLog",
                schema: "public");

            migrationBuilder.DropTable(
                name: "PurchaseOrderDetail",
                schema: "public");

            migrationBuilder.DropTable(
                name: "SaleOrderDetail",
                schema: "public");

            migrationBuilder.DropTable(
                name: "JobOrder",
                schema: "public");

            migrationBuilder.DropTable(
                name: "PurchaseOrderMaster",
                schema: "public");

            migrationBuilder.DropTable(
                name: "SaleOrderMaster",
                schema: "public");

            migrationBuilder.DropIndex(
                name: "ix_sale_master_job_order_v_no",
                schema: "public",
                table: "SaleMaster");

            migrationBuilder.DropIndex(
                name: "ix_sale_master_sale_order_v_no",
                schema: "public",
                table: "SaleMaster");

            migrationBuilder.DropIndex(
                name: "ix_purchase_master_job_order_v_no",
                schema: "public",
                table: "PurchaseMaster");

            migrationBuilder.DropIndex(
                name: "ix_purchase_master_purchase_order_v_no",
                schema: "public",
                table: "PurchaseMaster");

            migrationBuilder.DropColumn(
                name: "job_order_v_no",
                schema: "public",
                table: "SaleMaster");

            migrationBuilder.DropColumn(
                name: "sale_order_v_no",
                schema: "public",
                table: "SaleMaster");

            migrationBuilder.DropColumn(
                name: "job_order_v_no",
                schema: "public",
                table: "PurchaseMaster");

            migrationBuilder.DropColumn(
                name: "purchase_order_v_no",
                schema: "public",
                table: "PurchaseMaster");
        }
    }
}
