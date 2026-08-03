using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reporting_System.Migrations
{
    /// <inheritdoc />
    public partial class MergeUploadPermissionsIntoDesign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CanUploadDataSources",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "CanUploadTemplates",
                table: "AspNetUsers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CanUploadDataSources",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "CanUploadTemplates",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
