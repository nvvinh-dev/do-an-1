using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SmartRent.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddComplaints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "listing_suspended_at",
                table: "users",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "complaints",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    complainant_user_id = table.Column<long>(type: "bigint", nullable: false),
                    target_type = table.Column<string>(type: "text", nullable: false),
                    target_id = table.Column<long>(type: "bigint", nullable: false),
                    accused_user_id = table.Column<long>(type: "bigint", nullable: true),
                    category = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    accepted_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    resolution_note = table.Column<string>(type: "text", nullable: true),
                    resolution_actions = table.Column<string[]>(type: "text[]", nullable: true),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resolved_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_complaints", x => x.id);
                    table.CheckConstraint("ck_complaints_category", "category IN ('TinGiaMao', 'LuaDao', 'ViPhamThoaThuan', 'KhauTruThanhLy', 'QuayRoi', 'Khac')");
                    table.CheckConstraint("ck_complaints_resolution_actions", "resolution_actions IS NULL OR (cardinality(resolution_actions) >= 1 AND resolution_actions <@ ARRAY['CanhCao', 'AnTin', 'GoAnTin', 'AnMoiTin', 'GoAnMoiTin', 'KhoaTaiKhoan', 'ThuHoiVaiTroChuTro']::text[])");
                    table.CheckConstraint("ck_complaints_resolution_actions_da_xu_ly", "(status = 'DaXuLy') = (resolution_actions IS NOT NULL)");
                    table.CheckConstraint("ck_complaints_resolution_note", "status NOT IN ('DaXuLy', 'BacBo') OR resolution_note IS NOT NULL");
                    table.CheckConstraint("ck_complaints_status", "status IN ('ChoXuLy', 'DangXemXet', 'ChoBoSung', 'DaXuLy', 'BacBo', 'DaDong')");
                    table.CheckConstraint("ck_complaints_target_type", "target_type IN ('Room', 'Contract', 'Invoice', 'MaintenanceRequest', 'RoommateProfile')");
                    table.ForeignKey(
                        name: "fk_complaints_users_accepted_by_user_id",
                        column: x => x.accepted_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_complaints_users_accused_user_id",
                        column: x => x.accused_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_complaints_users_complainant_user_id",
                        column: x => x.complainant_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_complaints_users_resolved_by_user_id",
                        column: x => x.resolved_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "complaint_supplements",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    complaint_id = table.Column<long>(type: "bigint", nullable: false),
                    request_note = table.Column<string>(type: "text", nullable: false),
                    requested_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    response_text = table.Column<string>(type: "text", nullable: true),
                    responded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_complaint_supplements", x => x.id);
                    table.ForeignKey(
                        name: "fk_complaint_supplements_complaints_complaint_id",
                        column: x => x.complaint_id,
                        principalTable: "complaints",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_complaint_supplements_users_requested_by_user_id",
                        column: x => x.requested_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "complaint_images",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    complaint_id = table.Column<long>(type: "bigint", nullable: false),
                    complaint_supplement_id = table.Column<long>(type: "bigint", nullable: true),
                    url = table.Column<string>(type: "text", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_complaint_images", x => x.id);
                    table.ForeignKey(
                        name: "fk_complaint_images_complaint_supplements_complaint_supplement",
                        column: x => x.complaint_supplement_id,
                        principalTable: "complaint_supplements",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_complaint_images_complaints_complaint_id",
                        column: x => x.complaint_id,
                        principalTable: "complaints",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_complaint_images_complaint_id",
                table: "complaint_images",
                column: "complaint_id");

            migrationBuilder.CreateIndex(
                name: "ix_complaint_images_complaint_supplement_id",
                table: "complaint_images",
                column: "complaint_supplement_id");

            migrationBuilder.CreateIndex(
                name: "ix_complaint_supplements_complaint_id",
                table: "complaint_supplements",
                column: "complaint_id");

            migrationBuilder.CreateIndex(
                name: "ix_complaint_supplements_requested_by_user_id",
                table: "complaint_supplements",
                column: "requested_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_complaint_supplements_complaint_dang_cho",
                table: "complaint_supplements",
                column: "complaint_id",
                unique: true,
                filter: "responded_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_complaints_accepted_by_user_id",
                table: "complaints",
                column: "accepted_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_complaints_accused_user_id",
                table: "complaints",
                column: "accused_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_complaints_complainant_user_id",
                table: "complaints",
                column: "complainant_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_complaints_resolved_by_user_id",
                table: "complaints",
                column: "resolved_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_complaints_status_created_at",
                table: "complaints",
                columns: new[] { "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ux_complaints_complainant_target_dang_mo",
                table: "complaints",
                columns: new[] { "complainant_user_id", "target_type", "target_id" },
                unique: true,
                filter: "status IN ('ChoXuLy', 'DangXemXet', 'ChoBoSung')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "complaint_images");

            migrationBuilder.DropTable(
                name: "complaint_supplements");

            migrationBuilder.DropTable(
                name: "complaints");

            migrationBuilder.DropColumn(
                name: "listing_suspended_at",
                table: "users");
        }
    }
}
