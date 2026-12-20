using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Krvko_API.Migrations
{
    /// <inheritdoc />
    public partial class OdpovedTermina : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "odpovedan",
                table: "Termin",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "odpovedan",
                table: "Termin");
        }
    }
}
