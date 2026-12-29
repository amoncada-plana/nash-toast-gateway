using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plana.Toast.Gateway.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MenuData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "menu_item",
                columns: table => new
                {
                    restaurant_external_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    item_guid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    group_guid = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    tags = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_menu_item", x => new { x.restaurant_external_id, x.item_guid, x.group_guid });
                });

            migrationBuilder.CreateTable(
                name: "menu_sync",
                columns: table => new
                {
                    restaurant_external_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    property_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    toast_last_updated = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    last_success_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_error = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_menu_sync", x => x.restaurant_external_id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "menu_item");

            migrationBuilder.DropTable(
                name: "menu_sync");
        }
    }
}
