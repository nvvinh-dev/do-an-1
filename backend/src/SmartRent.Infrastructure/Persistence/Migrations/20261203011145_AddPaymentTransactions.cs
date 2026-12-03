using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SmartRent.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentTransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_contracts_deposit_received_method",
                table: "contracts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_contracts_deposit_refund_method",
                table: "contracts");

            migrationBuilder.AlterColumn<string>(
                name: "proof_image_url",
                table: "payment_reports",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<long>(
                name: "payment_transaction_id",
                table: "payment_reports",
                type: "bigint",
                nullable: true);

            // Các lượt báo đã có trước khi thêm cột đều là báo tay (database-design mục 6.3). Giá trị mặc định chỉ dùng
            // để gán cho dòng cũ, bỏ ngay sau đó để mỗi lượt mới phải ghi rõ nguồn.
            migrationBuilder.AddColumn<string>(
                name: "source",
                table: "payment_reports",
                type: "text",
                nullable: false,
                defaultValue: "BaoTay");

            migrationBuilder.Sql("ALTER TABLE payment_reports ALTER COLUMN source DROP DEFAULT;");

            migrationBuilder.CreateTable(
                name: "payment_transactions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    code = table.Column<string>(type: "text", nullable: false),
                    purpose = table.Column<string>(type: "text", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: true),
                    contract_id = table.Column<long>(type: "bigint", nullable: true),
                    payer_user_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    gateway_transaction_no = table.Column<string>(type: "text", nullable: true),
                    failure_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_transactions", x => x.id);
                    table.CheckConstraint("ck_payment_transactions_amount", "amount > 0");
                    table.CheckConstraint("ck_payment_transactions_khoan", "(purpose = 'HoaDon' AND invoice_id IS NOT NULL AND contract_id IS NULL) OR (purpose = 'TienCoc' AND contract_id IS NOT NULL AND invoice_id IS NULL)");
                    table.CheckConstraint("ck_payment_transactions_ly_do_that_bai", "status <> 'ThatBai' OR failure_reason IS NOT NULL");
                    table.CheckConstraint("ck_payment_transactions_purpose", "purpose IN ('HoaDon', 'TienCoc')");
                    table.CheckConstraint("ck_payment_transactions_status", "status IN ('ChoThanhToan', 'ThanhCong', 'ThatBai', 'DaHuy', 'HetHan')");
                    table.ForeignKey(
                        name: "fk_payment_transactions_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_transactions_invoices_invoice_id",
                        column: x => x.invoice_id,
                        principalTable: "invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_transactions_users_payer_user_id",
                        column: x => x.payer_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_payment_reports_payment_transaction_id",
                table: "payment_reports",
                column: "payment_transaction_id",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_reports_source",
                table: "payment_reports",
                sql: "source IN ('BaoTay', 'CongThanhToan')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_payment_reports_theo_nguon",
                table: "payment_reports",
                sql: "(source = 'BaoTay' AND proof_image_url IS NOT NULL AND payment_transaction_id IS NULL) OR (source = 'CongThanhToan' AND payment_transaction_id IS NOT NULL AND proof_image_url IS NULL AND confirmed_by_user_id IS NULL AND status = 'DaXacNhan')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_contracts_deposit_received_method",
                table: "contracts",
                sql: "deposit_received_method IN ('TienMat', 'ChuyenKhoan', 'CongThanhToan')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_contracts_deposit_refund_method",
                table: "contracts",
                sql: "deposit_refund_method IN ('TienMat', 'ChuyenKhoan', 'CongThanhToan')");

            migrationBuilder.CreateIndex(
                name: "ix_payment_transactions_code",
                table: "payment_transactions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_transactions_payer_user_id",
                table: "payment_transactions",
                column: "payer_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_payment_transactions_contract_cho_thanh_toan",
                table: "payment_transactions",
                column: "contract_id",
                unique: true,
                filter: "status = 'ChoThanhToan'");

            migrationBuilder.CreateIndex(
                name: "ux_payment_transactions_invoice_cho_thanh_toan",
                table: "payment_transactions",
                column: "invoice_id",
                unique: true,
                filter: "status = 'ChoThanhToan'");

            migrationBuilder.AddForeignKey(
                name: "fk_payment_reports_payment_transactions_payment_transaction_id",
                table: "payment_reports",
                column: "payment_transaction_id",
                principalTable: "payment_transactions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_payment_reports_payment_transactions_payment_transaction_id",
                table: "payment_reports");

            migrationBuilder.DropTable(
                name: "payment_transactions");

            migrationBuilder.DropIndex(
                name: "ix_payment_reports_payment_transaction_id",
                table: "payment_reports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_reports_source",
                table: "payment_reports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_payment_reports_theo_nguon",
                table: "payment_reports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_contracts_deposit_received_method",
                table: "contracts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_contracts_deposit_refund_method",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "payment_transaction_id",
                table: "payment_reports");

            migrationBuilder.DropColumn(
                name: "source",
                table: "payment_reports");

            migrationBuilder.AlterColumn<string>(
                name: "proof_image_url",
                table: "payment_reports",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_contracts_deposit_received_method",
                table: "contracts",
                sql: "deposit_received_method IN ('TienMat', 'ChuyenKhoan')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_contracts_deposit_refund_method",
                table: "contracts",
                sql: "deposit_refund_method IN ('TienMat', 'ChuyenKhoan')");
        }
    }
}
