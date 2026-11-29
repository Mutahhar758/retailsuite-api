using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Migrators.PostgreSQL.Migrations.Application
{
    /// <inheritdoc />
    public partial class RenameSaleSupplyAttachmentsToVoucherAttachments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "ak_sale_supply_attachments_id_tenant_id",
                schema: "public",
                table: "SaleSupplyAttachments");

            migrationBuilder.RenameTable(
                name: "SaleSupplyAttachments",
                schema: "public",
                newName: "VoucherAttachments",
                newSchema: "public");

            migrationBuilder.RenameIndex(
                name: "ix_sale_supply_attachments_v_type_v_no",
                schema: "public",
                table: "VoucherAttachments",
                newName: "ix_voucher_attachments_v_type_v_no");

            migrationBuilder.AddPrimaryKey(
                name: "ak_voucher_attachments_id_tenant_id",
                schema: "public",
                table: "VoucherAttachments",
                columns: new[] { "id", "tenant_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "ak_voucher_attachments_id_tenant_id",
                schema: "public",
                table: "VoucherAttachments");

            migrationBuilder.RenameTable(
                name: "VoucherAttachments",
                schema: "public",
                newName: "SaleSupplyAttachments",
                newSchema: "public");

            migrationBuilder.RenameIndex(
                name: "ix_voucher_attachments_v_type_v_no",
                schema: "public",
                table: "SaleSupplyAttachments",
                newName: "ix_sale_supply_attachments_v_type_v_no");

            migrationBuilder.AddPrimaryKey(
                name: "ak_sale_supply_attachments_id_tenant_id",
                schema: "public",
                table: "SaleSupplyAttachments",
                columns: new[] { "id", "tenant_id" });
        }
    }
}
