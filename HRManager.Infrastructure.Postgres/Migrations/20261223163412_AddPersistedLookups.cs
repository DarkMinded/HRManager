using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRManager.Infrastructure.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddPersistedLookups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuditOutcomes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditOutcomes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PermissionActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionActions", x => x.Id);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO "PermissionActions" ("Id", "Name", "IsDeleted", "CreatedAtUtc") VALUES
                    ('00000000-0000-0000-0000-000000000001', 'Read', FALSE, '2026-01-01T00:00:00Z'),
                    ('00000000-0000-0000-0000-000000000002', 'Write', FALSE, '2026-01-01T00:00:00Z'),
                    ('00000000-0000-0000-0000-000000000003', 'Execute', FALSE, '2026-01-01T00:00:00Z');

                INSERT INTO "AuditOutcomes" ("Id", "Name", "IsDeleted", "CreatedAtUtc") VALUES
                    ('00000000-0000-0000-0000-000000000011', 'Success', FALSE, '2026-01-01T00:00:00Z'),
                    ('00000000-0000-0000-0000-000000000012', 'Denied', FALSE, '2026-01-01T00:00:00Z'),
                    ('00000000-0000-0000-0000-000000000013', 'Failure', FALSE, '2026-01-01T00:00:00Z');
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "ActionId",
                table: "Permissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OutcomeId",
                table: "AuditLogs",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "Permissions"
                SET "ActionId" = (
                    SELECT "Id"
                    FROM "PermissionActions"
                    WHERE "Name" = CASE "Permissions"."Action"
                        WHEN 0 THEN 'Read'
                        WHEN 1 THEN 'Write'
                        WHEN 2 THEN 'Execute'
                    END
                );

                UPDATE "AuditLogs"
                SET "OutcomeId" = (
                    SELECT "Id"
                    FROM "AuditOutcomes"
                    WHERE "Name" = CASE "AuditLogs"."Outcome"
                        WHEN 0 THEN 'Success'
                        WHEN 1 THEN 'Denied'
                        WHEN 2 THEN 'Failure'
                    END
                );
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "ActionId",
                table: "Permissions",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "OutcomeId",
                table: "AuditLogs",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "Action",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "Outcome",
                table: "AuditLogs");

            migrationBuilder.CreateIndex(
                name: "IX_Permissions_ActionId",
                table: "Permissions",
                column: "ActionId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_OutcomeId",
                table: "AuditLogs",
                column: "OutcomeId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditOutcomes_Name",
                table: "AuditOutcomes",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermissionActions_Name",
                table: "PermissionActions",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AuditLogs_AuditOutcomes_OutcomeId",
                table: "AuditLogs",
                column: "OutcomeId",
                principalTable: "AuditOutcomes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Permissions_PermissionActions_ActionId",
                table: "Permissions",
                column: "ActionId",
                principalTable: "PermissionActions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AuditLogs_AuditOutcomes_OutcomeId",
                table: "AuditLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_Permissions_PermissionActions_ActionId",
                table: "Permissions");

            migrationBuilder.DropIndex(
                name: "IX_Permissions_ActionId",
                table: "Permissions");

            migrationBuilder.DropIndex(
                name: "IX_AuditLogs_OutcomeId",
                table: "AuditLogs");

            migrationBuilder.AddColumn<int>(
                name: "Action",
                table: "Permissions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Outcome",
                table: "AuditLogs",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "Permissions"
                SET "Action" = (
                    SELECT CASE "PermissionActions"."Name"
                        WHEN 'Read' THEN 0
                        WHEN 'Write' THEN 1
                        WHEN 'Execute' THEN 2
                    END
                    FROM "PermissionActions"
                    WHERE "PermissionActions"."Id" = "Permissions"."ActionId"
                );

                UPDATE "AuditLogs"
                SET "Outcome" = (
                    SELECT CASE "AuditOutcomes"."Name"
                        WHEN 'Success' THEN 0
                        WHEN 'Denied' THEN 1
                        WHEN 'Failure' THEN 2
                    END
                    FROM "AuditOutcomes"
                    WHERE "AuditOutcomes"."Id" = "AuditLogs"."OutcomeId"
                );
                """);

            migrationBuilder.AlterColumn<int>(
                name: "Action",
                table: "Permissions",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Outcome",
                table: "AuditLogs",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "ActionId",
                table: "Permissions");

            migrationBuilder.DropColumn(
                name: "OutcomeId",
                table: "AuditLogs");

            migrationBuilder.DropTable(
                name: "AuditOutcomes");

            migrationBuilder.DropTable(
                name: "PermissionActions");
        }
    }
}
