using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace A98M.Infrastructure.Portfolio.Migrations
{
    /// <inheritdoc />
    public partial class AddHomepageContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HomepageContents",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Culture = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false, collation: "Latin1_General_100_BIN2"),
                    SectionKey = table.Column<string>(type: "varchar(24)", unicode: false, maxLength: 24, nullable: false, collation: "Latin1_General_100_BIN2"),
                    FieldsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomepageContents", x => x.Id);
                    table.CheckConstraint("CK_HomepageContents_Culture", "[Culture] IN ('fa', 'en')");
                    table.CheckConstraint("CK_HomepageContents_FieldsJson", "[FieldsJson] IS NULL OR ISJSON([FieldsJson]) = 1");
                    table.CheckConstraint("CK_HomepageContents_SectionKey", "[SectionKey] IN ('Hero', 'Expertise', 'CaseStudies', 'FeaturedArticles', 'CareerJourney', 'Services', 'AboutMe', 'ContactCta')");
                });

            migrationBuilder.CreateTable(
                name: "HomepageExpertiseCards",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Culture = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false, collation: "Latin1_General_100_BIN2"),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TagsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LinkUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomepageExpertiseCards", x => x.Id);
                    table.CheckConstraint("CK_HomepageExpertiseCards_Culture", "[Culture] IN ('fa', 'en')");
                    table.CheckConstraint("CK_HomepageExpertiseCards_SortOrder", "[SortOrder] BETWEEN 1 AND 4");
                    table.CheckConstraint("CK_HomepageExpertiseCards_TagsJson", "ISJSON([TagsJson]) = 1");
                });

            migrationBuilder.CreateTable(
                name: "HomepageServiceCards",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Culture = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false, collation: "Latin1_General_100_BIN2"),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Icon = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomepageServiceCards", x => x.Id);
                    table.CheckConstraint("CK_HomepageServiceCards_Culture", "[Culture] IN ('fa', 'en')");
                    table.CheckConstraint("CK_HomepageServiceCards_SortOrder", "[SortOrder] BETWEEN 1 AND 4");
                });

            migrationBuilder.CreateTable(
                name: "HomepageStats",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Culture = table.Column<string>(type: "varchar(2)", unicode: false, maxLength: 2, nullable: false, collation: "Latin1_General_100_BIN2"),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HomepageStats", x => x.Id);
                    table.CheckConstraint("CK_HomepageStats_Culture", "[Culture] IN ('fa', 'en')");
                    table.CheckConstraint("CK_HomepageStats_SortOrder", "[SortOrder] BETWEEN 1 AND 3");
                });

            migrationBuilder.CreateIndex(
                name: "IX_HomepageContents_Culture_SectionKey",
                schema: "portfolio",
                table: "HomepageContents",
                columns: new[] { "Culture", "SectionKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HomepageExpertiseCards_Culture_SortOrder",
                schema: "portfolio",
                table: "HomepageExpertiseCards",
                columns: new[] { "Culture", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HomepageServiceCards_Culture_SortOrder",
                schema: "portfolio",
                table: "HomepageServiceCards",
                columns: new[] { "Culture", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HomepageStats_Culture_SortOrder",
                schema: "portfolio",
                table: "HomepageStats",
                columns: new[] { "Culture", "SortOrder" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HomepageContents",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "HomepageExpertiseCards",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "HomepageServiceCards",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "HomepageStats",
                schema: "portfolio");
        }
    }
}
