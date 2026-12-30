using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlogApi.Migrations
{
    /// <inheritdoc />
    public partial class SyncCentralAnalyticsModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TimestampUtc",
                schema: "analytics",
                table: "PageEvents",
                newName: "Timestamp");

            migrationBuilder.RenameIndex(
                name: "IX_PageEvents_ContentId_EventType_TimestampUtc",
                schema: "analytics",
                table: "PageEvents",
                newName: "IX_PageEvents_ContentId_EventType_Timestamp");

            migrationBuilder.RenameIndex(
                name: "IX_PageEvents_ApplicationName_ContentType_TimestampUtc",
                schema: "analytics",
                table: "PageEvents",
                newName: "IX_PageEvents_ApplicationName_ContentType_Timestamp");

            migrationBuilder.RenameColumn(
                name: "TimestampUtc",
                schema: "analytics",
                table: "OperationLogs",
                newName: "Timestamp");

            migrationBuilder.RenameIndex(
                name: "IX_OperationLogs_ApplicationName_TimestampUtc",
                schema: "analytics",
                table: "OperationLogs",
                newName: "IX_OperationLogs_ApplicationName_Timestamp");

            migrationBuilder.RenameColumn(
                name: "TimestampUtc",
                schema: "analytics",
                table: "CrudAuditLogs",
                newName: "Timestamp");

            migrationBuilder.RenameIndex(
                name: "IX_CrudAuditLogs_ApplicationName_EntityName_TimestampUtc",
                schema: "analytics",
                table: "CrudAuditLogs",
                newName: "IX_CrudAuditLogs_ApplicationName_EntityName_Timestamp");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Timestamp",
                schema: "analytics",
                table: "PageEvents",
                newName: "TimestampUtc");

            migrationBuilder.RenameIndex(
                name: "IX_PageEvents_ContentId_EventType_Timestamp",
                schema: "analytics",
                table: "PageEvents",
                newName: "IX_PageEvents_ContentId_EventType_TimestampUtc");

            migrationBuilder.RenameIndex(
                name: "IX_PageEvents_ApplicationName_ContentType_Timestamp",
                schema: "analytics",
                table: "PageEvents",
                newName: "IX_PageEvents_ApplicationName_ContentType_TimestampUtc");

            migrationBuilder.RenameColumn(
                name: "Timestamp",
                schema: "analytics",
                table: "OperationLogs",
                newName: "TimestampUtc");

            migrationBuilder.RenameIndex(
                name: "IX_OperationLogs_ApplicationName_Timestamp",
                schema: "analytics",
                table: "OperationLogs",
                newName: "IX_OperationLogs_ApplicationName_TimestampUtc");

            migrationBuilder.RenameColumn(
                name: "Timestamp",
                schema: "analytics",
                table: "CrudAuditLogs",
                newName: "TimestampUtc");

            migrationBuilder.RenameIndex(
                name: "IX_CrudAuditLogs_ApplicationName_EntityName_Timestamp",
                schema: "analytics",
                table: "CrudAuditLogs",
                newName: "IX_CrudAuditLogs_ApplicationName_EntityName_TimestampUtc");
        }
    }
}
