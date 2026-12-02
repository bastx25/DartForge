using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DartForge.EF.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupTiebreakerMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsTiebreaker",
                table: "Groups",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SourceGroupId",
                table: "Groups",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Groups_SourceGroupId",
                table: "Groups",
                column: "SourceGroupId");

            migrationBuilder.AddForeignKey(
                name: "FK_Groups_Groups_SourceGroupId",
                table: "Groups",
                column: "SourceGroupId",
                principalTable: "Groups",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Groups_Groups_SourceGroupId",
                table: "Groups");

            migrationBuilder.DropIndex(
                name: "IX_Groups_SourceGroupId",
                table: "Groups");

            migrationBuilder.DropColumn(
                name: "IsTiebreaker",
                table: "Groups");

            migrationBuilder.DropColumn(
                name: "SourceGroupId",
                table: "Groups");
        }
    }
}
