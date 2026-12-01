// Licensed under the PolyForm Noncommercial License 1.0.0 - see the LICENSE file in the project root for details.

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reporter.Data.Migrations;

/// <inheritdoc />
public partial class AddItemTombstones : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "item_tombstones",
            columns: table => new
            {
                id = table.Column<Guid>(type: "TEXT", nullable: false),
                feed_id = table.Column<Guid>(type: "TEXT", nullable: false),
                guid_or_hash = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                deleted_at = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_item_tombstones", x => x.id);
                table.ForeignKey(
                    name: "FK_item_tombstones_feeds_feed_id",
                    column: x => x.feed_id,
                    principalTable: "feeds",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_item_tombstones_feed_id_guid_or_hash",
            table: "item_tombstones",
            columns: new[] { "feed_id", "guid_or_hash" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "item_tombstones");
    }
}
