using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Krvko_API.Migrations
{
    /// <inheritdoc />
    public partial class DodajPotrjenoObInKonkurencnost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "potrjeno_ob",
                table: "Darovanje",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "potrjeno_ob",
                table: "Darovanje");
        }
    }
}
