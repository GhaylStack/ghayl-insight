using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GhaylInsight.Migrations.PostgreSQL.Insight;

/// <inheritdoc />
public partial class _20261213113736_InitialInsight : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "insight");

        migrationBuilder.CreateTable(
            name: "Records",
            schema: "insight",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<string>(type: "text", nullable: false),
                OwnerId = table.Column<Guid>(type: "uuid", nullable: false),
                UnitId = table.Column<Guid>(type: "uuid", nullable: false),
                Shared = table.Column<bool>(type: "boolean", nullable: false),
                Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                Version = table.Column<int>(type: "integer", nullable: false),
                Payload = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Records", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ReportEvents",
            schema: "insight",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TenantId = table.Column<string>(type: "text", nullable: false),
                RecordId = table.Column<Guid>(type: "uuid", nullable: false),
                ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                Action = table.Column<string>(type: "text", nullable: false),
                Snapshot = table.Column<string>(type: "jsonb", nullable: true),
                Version = table.Column<int>(type: "integer", nullable: false),
                At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                Shared = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReportEvents", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Records_TenantId_OwnerId_Code",
            schema: "insight",
            table: "Records",
            columns: new[] { "TenantId", "OwnerId", "Code" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Records_TenantId_UnitId_Shared",
            schema: "insight",
            table: "Records",
            columns: new[] { "TenantId", "UnitId", "Shared" });

        migrationBuilder.CreateIndex(
            name: "IX_ReportEvents_TenantId_RecordId_At",
            schema: "insight",
            table: "ReportEvents",
            columns: new[] { "TenantId", "RecordId", "At" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Records",
            schema: "insight");

        migrationBuilder.DropTable(
            name: "ReportEvents",
            schema: "insight");
    }
}
