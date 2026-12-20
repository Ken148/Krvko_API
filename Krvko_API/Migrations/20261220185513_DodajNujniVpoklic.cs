using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Krvko_API.Migrations
{
    /// <inheritdoc />
    public partial class DodajNujniVpoklic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TK_Nujni_vpoklic",
                table: "Obvestilo",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Nujni_vpoklic",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    krvna_skupina = table.Column<string>(type: "varchar(3)", maxLength: 3, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    sporocilo = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ustvarjen_ob = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    zakljucen_ob = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Nujni_vpoklic", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Obvestilo_TK_Nujni_vpoklic",
                table: "Obvestilo",
                column: "TK_Nujni_vpoklic");

            migrationBuilder.AddForeignKey(
                name: "FK_Obvestilo_Nujni_vpoklic_TK_Nujni_vpoklic",
                table: "Obvestilo",
                column: "TK_Nujni_vpoklic",
                principalTable: "Nujni_vpoklic",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Obvestilo_Nujni_vpoklic_TK_Nujni_vpoklic",
                table: "Obvestilo");

            migrationBuilder.DropTable(
                name: "Nujni_vpoklic");

            migrationBuilder.DropIndex(
                name: "IX_Obvestilo_TK_Nujni_vpoklic",
                table: "Obvestilo");

            migrationBuilder.DropColumn(
                name: "TK_Nujni_vpoklic",
                table: "Obvestilo");
        }
    }
}
