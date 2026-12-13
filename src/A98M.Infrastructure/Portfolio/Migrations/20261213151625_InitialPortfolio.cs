using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace A98M.Infrastructure.Portfolio.Migrations
{
    /// <inheritdoc />
    public partial class InitialPortfolio : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "portfolio");

            migrationBuilder.CreateTable(
                name: "Listings",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Culture = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false),
                    Seo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Listings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Media",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EditToken = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ListingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Alt = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Caption = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RetiredUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Media", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Projects",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Culture = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Title = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CategoryLabel = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    Role = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Markdown = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DemoUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    GithubUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    CoverId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AlternateId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Seo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projects", x => x.Id);
                    table.UniqueConstraint("AK_Projects_Id_Culture", x => new { x.Id, x.Culture });
                });

            migrationBuilder.CreateTable(
                name: "Technologies",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    NormalizedName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Latin1_General_100_BIN2")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Technologies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Urls",
                schema: "portfolio",
                columns: table => new
                {
                    Culture = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Current = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Urls", x => new { x.Culture, x.Slug });
                });

            migrationBuilder.CreateTable(
                name: "MediaVariants",
                schema: "portfolio",
                columns: table => new
                {
                    Width = table.Column<int>(type: "int", nullable: false),
                    MediaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Height = table.Column<int>(type: "int", nullable: false),
                    FileKey = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MediaVariants", x => new { x.MediaId, x.Width });
                    table.ForeignKey(
                        name: "FK_MediaVariants_Media_MediaId",
                        column: x => x.MediaId,
                        principalSchema: "portfolio",
                        principalTable: "Media",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeaturedProjects",
                schema: "portfolio",
                columns: table => new
                {
                    Culture = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeaturedProjects", x => new { x.Culture, x.Position });
                    table.CheckConstraint("CK_FeaturedProjects_Position", "[Position] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_FeaturedProjects_Projects_ProjectId_Culture",
                        columns: x => new { x.ProjectId, x.Culture },
                        principalSchema: "portfolio",
                        principalTable: "Projects",
                        principalColumns: new[] { "Id", "Culture" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectTechnologies",
                schema: "portfolio",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TechnologyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectTechnologies", x => new { x.ProjectId, x.TechnologyId });
                    table.ForeignKey(
                        name: "FK_ProjectTechnologies_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalSchema: "portfolio",
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectTechnologies_Technologies_TechnologyId",
                        column: x => x.TechnologyId,
                        principalSchema: "portfolio",
                        principalTable: "Technologies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeaturedProjects_Culture_ProjectId",
                schema: "portfolio",
                table: "FeaturedProjects",
                columns: new[] { "Culture", "ProjectId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeaturedProjects_ProjectId_Culture",
                schema: "portfolio",
                table: "FeaturedProjects",
                columns: new[] { "ProjectId", "Culture" });

            migrationBuilder.CreateIndex(
                name: "IX_Listings_Culture",
                schema: "portfolio",
                table: "Listings",
                column: "Culture",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Media_EditToken",
                schema: "portfolio",
                table: "Media",
                column: "EditToken");

            migrationBuilder.CreateIndex(
                name: "IX_Media_ListingId",
                schema: "portfolio",
                table: "Media",
                column: "ListingId");

            migrationBuilder.CreateIndex(
                name: "IX_Media_ProjectId",
                schema: "portfolio",
                table: "Media",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Projects_Culture_Slug",
                schema: "portfolio",
                table: "Projects",
                columns: new[] { "Culture", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_Culture_SortOrder_Id",
                schema: "portfolio",
                table: "Projects",
                columns: new[] { "Culture", "SortOrder", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectTechnologies_TechnologyId",
                schema: "portfolio",
                table: "ProjectTechnologies",
                column: "TechnologyId");

            migrationBuilder.CreateIndex(
                name: "IX_Technologies_NormalizedName",
                schema: "portfolio",
                table: "Technologies",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Urls_ProjectId",
                schema: "portfolio",
                table: "Urls",
                column: "ProjectId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeaturedProjects",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "Listings",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "MediaVariants",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "ProjectTechnologies",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "Urls",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "Media",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "Projects",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "Technologies",
                schema: "portfolio");
        }
    }
}
