using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HRManager.Infrastructure.SqlServer.Migrations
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
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditOutcomes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PermissionActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionActions", x => x.Id);
                });

            migrationBuilder.Sql(
                """
                INSERT INTO [PermissionActions] ([Id], [Name], [IsDeleted], [CreatedAtUtc]) VALUES
                    ('00000000-0000-0000-0000-000000000001', N'Read', 0, '2026-01-01T00:00:00'),
                    ('00000000-0000-0000-0000-000000000002', N'Write', 0, '2026-01-01T00:00:00'),
                    ('00000000-0000-0000-0000-000000000003', N'Execute', 0, '2026-01-01T00:00:00');

                INSERT INTO [AuditOutcomes] ([Id], [Name], [IsDeleted], [CreatedAtUtc]) VALUES
                    ('00000000-0000-0000-0000-000000000011', N'Success', 0, '2026-01-01T00:00:00'),
                    ('00000000-0000-0000-0000-000000000012', N'Denied', 0, '2026-01-01T00:00:00'),
                    ('00000000-0000-0000-0000-000000000013', N'Failure', 0, '2026-01-01T00:00:00');
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "ActionId",
                table: "Permissions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OutcomeId",
                table: "AuditLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE [Permissions]
                SET [ActionId] = (
                    SELECT [Id]
                    FROM [PermissionActions]
                    WHERE [Name] = CASE [Permissions].[Action]
                        WHEN 0 THEN N'Read'
                        WHEN 1 THEN N'Write'
                        WHEN 2 THEN N'Execute'
                    END
                );

                UPDATE [AuditLogs]
                SET [OutcomeId] = (
                    SELECT [Id]
                    FROM [AuditOutcomes]
                    WHERE [Name] = CASE [AuditLogs].[Outcome]
                        WHEN 0 THEN N'Success'
                        WHEN 1 THEN N'Denied'
                        WHEN 2 THEN N'Failure'
                    END
                );
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "ActionId",
                table: "Permissions",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "OutcomeId",
                table: "AuditLogs",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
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
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Outcome",
                table: "AuditLogs",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE [Permissions]
                SET [Action] = (
                    SELECT CASE [PermissionActions].[Name]
                        WHEN N'Read' THEN 0
                        WHEN N'Write' THEN 1
                        WHEN N'Execute' THEN 2
                    END
                    FROM [PermissionActions]
                    WHERE [PermissionActions].[Id] = [Permissions].[ActionId]
                );

                UPDATE [AuditLogs]
                SET [Outcome] = (
                    SELECT CASE [AuditOutcomes].[Name]
                        WHEN N'Success' THEN 0
                        WHEN N'Denied' THEN 1
                        WHEN N'Failure' THEN 2
                    END
                    FROM [AuditOutcomes]
                    WHERE [AuditOutcomes].[Id] = [AuditLogs].[OutcomeId]
                );
                """);

            migrationBuilder.AlterColumn<int>(
                name: "Action",
                table: "Permissions",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "Outcome",
                table: "AuditLogs",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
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
