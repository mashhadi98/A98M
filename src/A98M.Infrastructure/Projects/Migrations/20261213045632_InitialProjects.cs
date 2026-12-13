using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace A98M.Infrastructure.Projects.Migrations
{
    /// <inheritdoc />
    public partial class InitialProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "projects");

            migrationBuilder.CreateTable(
                name: "Projects",
                schema: "projects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Language = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Title = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CategoryLabel = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    MarkdownBody = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Role = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    DemoUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    GithubUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    SeoTitle = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: true),
                    SeoDescription = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projects", x => x.Id);
                    table.UniqueConstraint("AK_Projects_Language_Id", x => new { x.Language, x.Id });
                    table.CheckConstraint("CK_Projects_Language", "[Language] IN ('fa', 'en')");
                    table.CheckConstraint("CK_Projects_SortOrder", "[SortOrder] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Technologies",
                schema: "projects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false, collation: "Latin1_General_100_BIN2")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Technologies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Covers",
                schema: "projects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Alt = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Covers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Covers_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "projects",
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeaturedProjects",
                schema: "projects",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Language = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeaturedProjects", x => new { x.Language, x.ProjectId });
                    table.CheckConstraint("CK_FeaturedProjects_Position", "[Position] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_FeaturedProjects_Projects_Language_ProjectId",
                        columns: x => new { x.Language, x.ProjectId },
                        principalSchema: "projects",
                        principalTable: "Projects",
                        principalColumns: new[] { "Language", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Urls",
                schema: "projects",
                columns: table => new
                {
                    Language = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Slug = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Urls", x => new { x.Language, x.Slug });
                    table.CheckConstraint("CK_ProjectUrls_Language", "[Language] IN ('fa', 'en')");
                    table.CheckConstraint("CK_ProjectUrls_State", "([ProjectId] IS NOT NULL AND [DeletedAtUtc] IS NULL)\nOR ([ProjectId] IS NULL AND [DeletedAtUtc] IS NOT NULL AND [IsCurrent] = 0)");
                    table.ForeignKey(
                        name: "FK_Urls_Projects_Language_ProjectId",
                        columns: x => new { x.Language, x.ProjectId },
                        principalSchema: "projects",
                        principalTable: "Projects",
                        principalColumns: new[] { "Language", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectTechnologies",
                schema: "projects",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TechnologyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectTechnologies", x => new { x.ProjectId, x.TechnologyId });
                    table.CheckConstraint("CK_ProjectTechnologies_Position", "[Position] > 0");
                    table.ForeignKey(
                        name: "FK_ProjectTechnologies_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "projects",
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectTechnologies_Technologies_TechnologyId",
                        column: x => x.TechnologyId,
                        principalSchema: "projects",
                        principalTable: "Technologies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CoverVariants",
                schema: "projects",
                columns: table => new
                {
                    Width = table.Column<int>(type: "int", nullable: false),
                    CoverId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Height = table.Column<int>(type: "int", nullable: false),
                    FileKey = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoverVariants", x => new { x.CoverId, x.Width });
                    table.CheckConstraint("CK_CoverVariants_Dimensions", "[Width] > 0 AND [Height] > 0");
                    table.ForeignKey(
                        name: "FK_CoverVariants_Covers_CoverId",
                        column: x => x.CoverId,
                        principalSchema: "projects",
                        principalTable: "Covers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Covers_ProjectId",
                schema: "projects",
                table: "Covers",
                column: "ProjectId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CoverVariants_FileKey",
                schema: "projects",
                table: "CoverVariants",
                column: "FileKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeaturedProjects_Language_Position",
                schema: "projects",
                table: "FeaturedProjects",
                columns: new[] { "Language", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_Language_Slug",
                schema: "projects",
                table: "Projects",
                columns: new[] { "Language", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_Language_SortOrder_Id",
                schema: "projects",
                table: "Projects",
                columns: new[] { "Language", "SortOrder", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTechnologies_ProjectId_Position",
                schema: "projects",
                table: "ProjectTechnologies",
                columns: new[] { "ProjectId", "Position" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTechnologies_TechnologyId",
                schema: "projects",
                table: "ProjectTechnologies",
                column: "TechnologyId");

            migrationBuilder.CreateIndex(
                name: "IX_Technologies_NormalizedName",
                schema: "projects",
                table: "Technologies",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Urls_Language_ProjectId_IsCurrent",
                schema: "projects",
                table: "Urls",
                columns: new[] { "Language", "ProjectId", "IsCurrent" },
                unique: true,
                filter: "[IsCurrent] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CoverVariants",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "FeaturedProjects",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "ProjectTechnologies",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "Urls",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "Covers",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "Technologies",
                schema: "projects");

            migrationBuilder.DropTable(
                name: "Projects",
                schema: "projects");
        }
    }
}
