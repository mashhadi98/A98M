using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace A98M.Infrastructure.Portfolio.Migrations
{
    /// <inheritdoc />
    public partial class AddHomepagePortraits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "HomepageContentId",
                schema: "portfolio",
                table: "Media",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HomepageCulture",
                schema: "portfolio",
                table: "Media",
                type: "varchar(2)",
                unicode: false,
                maxLength: 2,
                nullable: true,
                collation: "Latin1_General_100_BIN2");

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                schema: "portfolio",
                table: "HomepageContents",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Media_HomepageContentId",
                schema: "portfolio",
                table: "Media",
                column: "HomepageContentId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Media_HomepageOwner",
                schema: "portfolio",
                table: "Media",
                sql: "([HomepageCulture] IS NULL AND [HomepageContentId] IS NULL) OR ([HomepageCulture] IS NOT NULL AND [HomepageCulture] IN ('fa', 'en') AND [ProjectId] IS NULL AND [ListingId] IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_Media_HomepageContents_HomepageContentId",
                schema: "portfolio",
                table: "Media",
                column: "HomepageContentId",
                principalSchema: "portfolio",
                principalTable: "HomepageContents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Media_HomepageContents_HomepageContentId",
                schema: "portfolio",
                table: "Media");

            migrationBuilder.DropIndex(
                name: "IX_Media_HomepageContentId",
                schema: "portfolio",
                table: "Media");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Media_HomepageOwner",
                schema: "portfolio",
                table: "Media");

            migrationBuilder.DropColumn(
                name: "HomepageContentId",
                schema: "portfolio",
                table: "Media");

            migrationBuilder.DropColumn(
                name: "HomepageCulture",
                schema: "portfolio",
                table: "Media");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "portfolio",
                table: "HomepageContents");
        }
    }
}
