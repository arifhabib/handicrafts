using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Market.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductPersonalizationType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PersonalizationTypeId",
                table: "Products",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_PersonalizationTypeId",
                table: "Products",
                column: "PersonalizationTypeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Products_PersonalizationTypes_PersonalizationTypeId",
                table: "Products",
                column: "PersonalizationTypeId",
                principalTable: "PersonalizationTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Products_PersonalizationTypes_PersonalizationTypeId",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_PersonalizationTypeId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "PersonalizationTypeId",
                table: "Products");
        }
    }
}
