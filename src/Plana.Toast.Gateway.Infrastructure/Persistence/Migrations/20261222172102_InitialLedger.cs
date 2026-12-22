using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Plana.Toast.Gateway.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "toast_transaction",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    toast_transaction_guid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    transaction_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    property_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    restaurant_external_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    identifier_hash = table.Column<byte[]>(type: "bytea", nullable: true),
                    identifier_hash_key_id = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    provider_key = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                    provider_player_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    order_guid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    check_guid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    check_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    reversed_transaction_guid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    status = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    response_http_status = table.Column<short>(type: "smallint", nullable: true),
                    response_body = table.Column<string>(type: "text", nullable: true),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_toast_transaction", x => x.id);
                    table.CheckConstraint("ck_toast_transaction_status", "status IN ('PROCESSING', 'COMPLETED')");
                });

            migrationBuilder.CreateTable(
                name: "ledger_entry",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    toast_transaction_id = table.Column<long>(type: "bigint", nullable: true),
                    property_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    entry_type = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    value_kind = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    origin = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    status_reason = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    provider_key = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    provider_player_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    provider_account_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    idempotency_key = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    provider_transaction_id = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    original_entry_id = table.Column<long>(type: "bigint", nullable: true),
                    offer_identifier = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    applied_discount_guid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    points = table.Column<long>(type: "bigint", nullable: true),
                    points_per_dollar = table.Column<int>(type: "integer", nullable: true),
                    eligible_total = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    needs_review = table.Column<bool>(type: "boolean", nullable: false),
                    employee_ref = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    toast_business_date = table.Column<DateOnly>(type: "date", nullable: true),
                    gaming_date = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    posted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ledger_entry", x => x.id);
                    table.CheckConstraint("ck_ledger_entry_amount_positive", "amount > 0");
                    table.CheckConstraint("ck_ledger_entry_credit_has_debit", "(entry_type = 'CREDIT') = (original_entry_id IS NOT NULL)");
                    table.CheckConstraint("ck_ledger_entry_entry_type", "entry_type IN ('DEBIT', 'CREDIT')");
                    table.CheckConstraint("ck_ledger_entry_key_unless_rejected", "status = 'REJECTED' OR idempotency_key IS NOT NULL");
                    table.CheckConstraint("ck_ledger_entry_origin", "origin IN ('TOAST', 'SAFETY_NET', 'RECONCILIATION', 'MANUAL')");
                    table.CheckConstraint("ck_ledger_entry_points_have_rate", "(value_kind = 'POINTS') = (points IS NOT NULL AND points_per_dollar IS NOT NULL)");
                    table.CheckConstraint("ck_ledger_entry_status", "status IN ('PENDING', 'POSTED', 'REVERSED', 'FAILED', 'REJECTED')");
                    table.CheckConstraint("ck_ledger_entry_value_kind", "value_kind IN ('POINTS', 'COMPS')");
                    table.ForeignKey(
                        name: "fk_ledger_entry_original_entry",
                        column: x => x.original_entry_id,
                        principalTable: "ledger_entry",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_ledger_entry_toast_transaction",
                        column: x => x.toast_transaction_id,
                        principalTable: "toast_transaction",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ledger_entry_history",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    ledger_entry_id = table.Column<long>(type: "bigint", nullable: false),
                    old_status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    new_status = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    reason = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    changed_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ledger_entry_history", x => x.id);
                    table.ForeignKey(
                        name: "fk_ledger_entry_history_ledger_entry",
                        column: x => x.ledger_entry_id,
                        principalTable: "ledger_entry",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_ledger_entry_needs_review",
                table: "ledger_entry",
                column: "updated_at",
                filter: "needs_review");

            migrationBuilder.CreateIndex(
                name: "ix_ledger_entry_pending",
                table: "ledger_entry",
                column: "created_at",
                filter: "status = 'PENDING'");

            migrationBuilder.CreateIndex(
                name: "ix_ledger_entry_property_gaming_date",
                table: "ledger_entry",
                columns: new[] { "property_id", "gaming_date" });

            migrationBuilder.CreateIndex(
                name: "ix_ledger_entry_toast_transaction_id",
                table: "ledger_entry",
                column: "toast_transaction_id");

            migrationBuilder.CreateIndex(
                name: "ux_ledger_entry_idempotency_key",
                table: "ledger_entry",
                column: "idempotency_key",
                unique: true,
                filter: "status <> 'FAILED'");

            migrationBuilder.CreateIndex(
                name: "ux_ledger_entry_one_credit_per_debit",
                table: "ledger_entry",
                column: "original_entry_id",
                unique: true,
                filter: "entry_type = 'CREDIT' AND status <> 'FAILED'");

            migrationBuilder.CreateIndex(
                name: "ix_ledger_entry_history_ledger_entry_id",
                table: "ledger_entry_history",
                column: "ledger_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_toast_transaction_check_guid",
                table: "toast_transaction",
                column: "check_guid");

            migrationBuilder.CreateIndex(
                name: "ux_toast_transaction_guid_type",
                table: "toast_transaction",
                columns: new[] { "toast_transaction_guid", "transaction_type" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ledger_entry_history");

            migrationBuilder.DropTable(
                name: "ledger_entry");

            migrationBuilder.DropTable(
                name: "toast_transaction");
        }
    }
}
