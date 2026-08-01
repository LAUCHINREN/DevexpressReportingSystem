using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reporting_System.Migrations
{
    /// <inheritdoc />
    public partial class RemoveReportDefinitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReportRuns");

            migrationBuilder.DropTable(
                name: "ReportDefinitions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReportDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BodyTemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    DataSourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    LetterheadTemplateId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DefaultFilterJson = table.Column<string>(type: "text", nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReportDefinitions_DataSources_DataSourceId",
                        column: x => x.DataSourceId,
                        principalTable: "DataSources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportDefinitions_Templates_BodyTemplateId",
                        column: x => x.BodyTemplateId,
                        principalTable: "Templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReportDefinitions_Templates_LetterheadTemplateId",
                        column: x => x.LetterheadTemplateId,
                        principalTable: "Templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReportRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReportDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                    FilterJson = table.Column<string>(type: "text", nullable: true),
                    Format = table.Column<int>(type: "integer", nullable: false),
                    OutputRelativePath = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportRuns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReportRuns_ReportDefinitions_ReportDefinitionId",
                        column: x => x.ReportDefinitionId,
                        principalTable: "ReportDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReportDefinitions_BodyTemplateId",
                table: "ReportDefinitions",
                column: "BodyTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportDefinitions_DataSourceId",
                table: "ReportDefinitions",
                column: "DataSourceId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportDefinitions_LetterheadTemplateId",
                table: "ReportDefinitions",
                column: "LetterheadTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportDefinitions_TenantId",
                table: "ReportDefinitions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportRuns_CreatedAt",
                table: "ReportRuns",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ReportRuns_ReportDefinitionId",
                table: "ReportRuns",
                column: "ReportDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportRuns_TenantId",
                table: "ReportRuns",
                column: "TenantId");
        }
    }
}
