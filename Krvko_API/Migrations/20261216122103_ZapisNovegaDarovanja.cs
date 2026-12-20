using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Krvko_API.Migrations
{
    /// <inheritdoc />
    public partial class ZapisNovegaDarovanja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Darovanje_Termin_TK_Termin",
                table: "Darovanje");


            migrationBuilder.AlterColumn<int>(
                name: "TK_Termin",
                table: "Darovanje",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "TK_Lokacija_darovanja",
                table: "Darovanje",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "datum_darovanja",
                table: "Darovanje",
                type: "date",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Darovanje_TK_Krvodajalec_datum_darovanja",
                table: "Darovanje",
                columns: new[] { "TK_Krvodajalec", "datum_darovanja" },
                unique: true);
            migrationBuilder.DropIndex(
                name: "IX_Darovanje_TK_Krvodajalec",
                table: "Darovanje");

            migrationBuilder.CreateIndex(
                name: "IX_Darovanje_TK_Lokacija_darovanja",
                table: "Darovanje",
                column: "TK_Lokacija_darovanja");

            migrationBuilder.AddForeignKey(
                name: "FK_Darovanje_Lokacija_darovanja_TK_Lokacija_darovanja",
                table: "Darovanje",
                column: "TK_Lokacija_darovanja",
                principalTable: "Lokacija_darovanja",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Darovanje_Termin_TK_Termin",
                table: "Darovanje",
                column: "TK_Termin",
                principalTable: "Termin",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Darovanje_Lokacija_darovanja_TK_Lokacija_darovanja",
                table: "Darovanje");

            migrationBuilder.DropForeignKey(
                name: "FK_Darovanje_Termin_TK_Termin",
                table: "Darovanje");

            migrationBuilder.CreateIndex(
                name: "IX_Darovanje_TK_Krvodajalec",
                table: "Darovanje",
                column: "TK_Krvodajalec");
            migrationBuilder.DropIndex(
                name: "IX_Darovanje_TK_Krvodajalec_datum_darovanja",
                table: "Darovanje");

            migrationBuilder.DropIndex(
                name: "IX_Darovanje_TK_Lokacija_darovanja",
                table: "Darovanje");

            migrationBuilder.DropColumn(
                name: "TK_Lokacija_darovanja",
                table: "Darovanje");

            migrationBuilder.DropColumn(
                name: "datum_darovanja",
                table: "Darovanje");

            migrationBuilder.AlterColumn<int>(
                name: "TK_Termin",
                table: "Darovanje",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);


            migrationBuilder.AddForeignKey(
                name: "FK_Darovanje_Termin_TK_Termin",
                table: "Darovanje",
                column: "TK_Termin",
                principalTable: "Termin",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
