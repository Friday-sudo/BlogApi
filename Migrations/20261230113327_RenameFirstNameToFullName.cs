using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlogApi.Migrations
{
    /// <inheritdoc />
    public partial class RenameFirstNameToFullName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                schema: "dbo",
                table: "Users",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                schema: "dbo",
                table: "Comments",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                schema: "dbo",
                table: "Comments",
                newName: "CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_Comments_PostId_CreatedAtUtc",
                schema: "dbo",
                table: "Comments",
                newName: "IX_Comments_PostId_CreatedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                schema: "dbo",
                table: "Categories",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "UpdatedAtUtc",
                schema: "dbo",
                table: "BlogPosts",
                newName: "UpdatedAt");

            migrationBuilder.RenameColumn(
                name: "PublishedAtUtc",
                schema: "dbo",
                table: "BlogPosts",
                newName: "PublishedAt");

            migrationBuilder.RenameColumn(
                name: "CreatedAtUtc",
                schema: "dbo",
                table: "BlogPosts",
                newName: "CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_BlogPosts_Status_CreatedAtUtc",
                schema: "dbo",
                table: "BlogPosts",
                newName: "IX_BlogPosts_Status_CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                schema: "dbo",
                table: "Users",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                schema: "dbo",
                table: "Comments",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                schema: "dbo",
                table: "Comments",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameIndex(
                name: "IX_Comments_PostId_CreatedAt",
                schema: "dbo",
                table: "Comments",
                newName: "IX_Comments_PostId_CreatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                schema: "dbo",
                table: "Categories",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "UpdatedAt",
                schema: "dbo",
                table: "BlogPosts",
                newName: "UpdatedAtUtc");

            migrationBuilder.RenameColumn(
                name: "PublishedAt",
                schema: "dbo",
                table: "BlogPosts",
                newName: "PublishedAtUtc");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                schema: "dbo",
                table: "BlogPosts",
                newName: "CreatedAtUtc");

            migrationBuilder.RenameIndex(
                name: "IX_BlogPosts_Status_CreatedAt",
                schema: "dbo",
                table: "BlogPosts",
                newName: "IX_BlogPosts_Status_CreatedAtUtc");
        }
    }
}
