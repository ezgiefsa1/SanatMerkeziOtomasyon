using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SanatMerkezi.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class EserGorselVeDurum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Durum",
                table: "Eserler",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<byte[]>(
                name: "Gorsel",
                table: "Eserler",
                type: "varbinary(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Durum",
                table: "Eserler");

            migrationBuilder.DropColumn(
                name: "Gorsel",
                table: "Eserler");
        }
    }
}
