using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reporting_System.Migrations
{
    /// <inheritdoc />
    public partial class AddTemplateDefaultDataSource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DefaultDataSourceId",
                table: "Templates",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Templates_DefaultDataSourceId",
                table: "Templates",
                column: "DefaultDataSourceId");

            migrationBuilder.AddForeignKey(
                name: "FK_Templates_DataSources_DefaultDataSourceId",
                table: "Templates",
                column: "DefaultDataSourceId",
                principalTable: "DataSources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Templates_DataSources_DefaultDataSourceId",
                table: "Templates");

            migrationBuilder.DropIndex(
                name: "IX_Templates_DefaultDataSourceId",
                table: "Templates");

            migrationBuilder.DropColumn(
                name: "DefaultDataSourceId",
                table: "Templates");
        }
    }
}
