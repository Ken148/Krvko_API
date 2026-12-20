using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Krvko_API.Migrations
{
    /// <inheritdoc />
    public partial class DodajLokacijeKrvodajalcemInZdravnikom : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "aktivna",
                table: "Lokacija_darovanja",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "TK_Lokacija_darovanja",
                table: "Krvodajalec",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Zdravnik_lokacija",
                columns: table => new
                {
                    TK_Zdravnik = table.Column<int>(type: "int", nullable: false),
                    TK_Lokacija_darovanja = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zdravnik_lokacija", x => new { x.TK_Zdravnik, x.TK_Lokacija_darovanja });
                    table.ForeignKey(
                        name: "FK_Zdravnik_lokacija_Lokacija_darovanja_TK_Lokacija_darovanja",
                        column: x => x.TK_Lokacija_darovanja,
                        principalTable: "Lokacija_darovanja",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Zdravnik_lokacija_Zdravnik_TK_Zdravnik",
                        column: x => x.TK_Zdravnik,
                        principalTable: "Zdravnik",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.UpdateData(
                table: "Lokacija_darovanja",
                keyColumn: "id",
                keyValue: 1,
                column: "aktivna",
                value: true);

            migrationBuilder.UpdateData(
                table: "Lokacija_darovanja",
                keyColumn: "id",
                keyValue: 2,
                column: "aktivna",
                value: true);

            migrationBuilder.UpdateData(
                table: "Lokacija_darovanja",
                keyColumn: "id",
                keyValue: 3,
                column: "aktivna",
                value: true);

            migrationBuilder.CreateIndex(
                name: "IX_Krvodajalec_TK_Lokacija_darovanja",
                table: "Krvodajalec",
                column: "TK_Lokacija_darovanja");

            migrationBuilder.CreateIndex(
                name: "IX_Zdravnik_lokacija_TK_Lokacija_darovanja",
                table: "Zdravnik_lokacija",
                column: "TK_Lokacija_darovanja");

            migrationBuilder.AddForeignKey(
                name: "FK_Krvodajalec_Lokacija_darovanja_TK_Lokacija_darovanja",
                table: "Krvodajalec",
                column: "TK_Lokacija_darovanja",
                principalTable: "Lokacija_darovanja",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Krvodajalec_Lokacija_darovanja_TK_Lokacija_darovanja",
                table: "Krvodajalec");

            migrationBuilder.DropTable(
                name: "Zdravnik_lokacija");

            migrationBuilder.DropIndex(
                name: "IX_Krvodajalec_TK_Lokacija_darovanja",
                table: "Krvodajalec");

            migrationBuilder.DropColumn(
                name: "aktivna",
                table: "Lokacija_darovanja");

            migrationBuilder.DropColumn(
                name: "TK_Lokacija_darovanja",
                table: "Krvodajalec");
        }
    }
}
