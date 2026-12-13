using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace A98M.Infrastructure.Portfolio.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkExperiences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkExperiences",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Culture = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false),
                    Company = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    StartMonth = table.Column<DateOnly>(type: "date", nullable: false),
                    EndMonth = table.Column<DateOnly>(type: "date", nullable: true),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    MarkdownDetails = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    AnchorKey = table.Column<string>(type: "varchar(47)", unicode: false, maxLength: 47, nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkExperiences", x => x.Id);
                    table.CheckConstraint("CK_WorkExperiences_Range", "[EndMonth] IS NULL OR [EndMonth] >= [StartMonth]");
                });

            migrationBuilder.CreateTable(
                name: "ExperienceTechnologies",
                schema: "portfolio",
                columns: table => new
                {
                    ExperienceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TechnologyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExperienceTechnologies", x => new { x.ExperienceId, x.TechnologyId });
                    table.ForeignKey(
                        name: "FK_ExperienceTechnologies_Technologies_TechnologyId",
                        column: x => x.TechnologyId,
                        principalSchema: "portfolio",
                        principalTable: "Technologies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExperienceTechnologies_WorkExperiences_ExperienceId",
                        column: x => x.ExperienceId,
                        principalSchema: "portfolio",
                        principalTable: "WorkExperiences",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExperienceTechnologies_TechnologyId",
                schema: "portfolio",
                table: "ExperienceTechnologies",
                column: "TechnologyId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkExperiences_AnchorKey",
                schema: "portfolio",
                table: "WorkExperiences",
                column: "AnchorKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkExperiences_Culture_StartMonth_SortOrder_Id",
                schema: "portfolio",
                table: "WorkExperiences",
                columns: new[] { "Culture", "StartMonth", "SortOrder", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ExperienceTechnologies",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "WorkExperiences",
                schema: "portfolio");
        }
    }
}
