using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Krvko_API.Migrations
{
    /// <inheritdoc />
    public partial class ZacetnaShema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Lokacija_darovanja",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    naziv = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    naslov = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    mesto = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    regija = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    prostor = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lokacija_darovanja", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Uporabnik",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    email = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    geslo_hash = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ustvarjen_ob = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    aktiven = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Uporabnik", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Admin",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    ime = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    priimek = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    TK_Uporabnik = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Admin", x => x.id);
                    table.ForeignKey(
                        name: "FK_Admin_Uporabnik_TK_Uporabnik",
                        column: x => x.TK_Uporabnik,
                        principalTable: "Uporabnik",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Krvodajalec",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    ime = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    priimek = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    krvna_skupina = table.Column<string>(type: "enum('A+','A-','B+','B-','AB+','AB-','0+','0-')", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    telefon = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    spol = table.Column<string>(type: "enum('M','Z')", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    datum_rojstva = table.Column<DateOnly>(type: "date", nullable: false),
                    TK_Uporabnik = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Krvodajalec", x => x.id);
                    table.ForeignKey(
                        name: "FK_Krvodajalec_Uporabnik_TK_Uporabnik",
                        column: x => x.TK_Uporabnik,
                        principalTable: "Uporabnik",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Zdravnik",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    ime = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    priimek = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    st_licence = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    TK_Uporabnik = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zdravnik", x => x.id);
                    table.ForeignKey(
                        name: "FK_Zdravnik_Uporabnik_TK_Uporabnik",
                        column: x => x.TK_Uporabnik,
                        principalTable: "Uporabnik",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Termin",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    TK_Zdravnik = table.Column<int>(type: "int", nullable: false),
                    TK_Lokacija_darovanja = table.Column<int>(type: "int", nullable: false),
                    datum_cas_dogodka = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    prosta_mesta = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Termin", x => x.id);
                    table.ForeignKey(
                        name: "FK_Termin_Lokacija_darovanja_TK_Lokacija_darovanja",
                        column: x => x.TK_Lokacija_darovanja,
                        principalTable: "Lokacija_darovanja",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Termin_Zdravnik_TK_Zdravnik",
                        column: x => x.TK_Zdravnik,
                        principalTable: "Zdravnik",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Darovanje",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    TK_Krvodajalec = table.Column<int>(type: "int", nullable: false),
                    TK_Termin = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "enum('rezervirano','opravljeno','preklicano')", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    potrdilo_izdano_ob = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    potrdil_zdravnik = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Darovanje", x => x.id);
                    table.ForeignKey(
                        name: "FK_Darovanje_Krvodajalec_TK_Krvodajalec",
                        column: x => x.TK_Krvodajalec,
                        principalTable: "Krvodajalec",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Darovanje_Termin_TK_Termin",
                        column: x => x.TK_Termin,
                        principalTable: "Termin",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Darovanje_Zdravnik_potrdil_zdravnik",
                        column: x => x.potrdil_zdravnik,
                        principalTable: "Zdravnik",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Obvestilo",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    vsebina = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    prebrano = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    poslano_ob = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    TK_Termin = table.Column<int>(type: "int", nullable: true),
                    TK_Uporabnik = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Obvestilo", x => x.id);
                    table.ForeignKey(
                        name: "FK_Obvestilo_Termin_TK_Termin",
                        column: x => x.TK_Termin,
                        principalTable: "Termin",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Obvestilo_Uporabnik_TK_Uporabnik",
                        column: x => x.TK_Uporabnik,
                        principalTable: "Uporabnik",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Zdravstveni_pregled",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    TK_Darovanje = table.Column<int>(type: "int", nullable: false),
                    TK_Zdravnik = table.Column<int>(type: "int", nullable: false),
                    hemoglobin = table.Column<decimal>(type: "decimal(4,1)", nullable: true),
                    krvni_tlak = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    teza_kg = table.Column<decimal>(type: "decimal(5,1)", nullable: true),
                    primeren = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    opombe = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    izveden_ob = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zdravstveni_pregled", x => x.id);
                    table.ForeignKey(
                        name: "FK_Zdravstveni_pregled_Darovanje_TK_Darovanje",
                        column: x => x.TK_Darovanje,
                        principalTable: "Darovanje",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Zdravstveni_pregled_Zdravnik_TK_Zdravnik",
                        column: x => x.TK_Zdravnik,
                        principalTable: "Zdravnik",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "Lokacija_darovanja",
                columns: new[] { "id", "mesto", "naslov", "naziv", "prostor", "regija" },
                values: new object[,]
                {
                    { 1, "Ljubljana", "Šlajmerjeva ulica 6", "Zavod RS za transfuzijsko medicino", "Pritličje", "Osrednjeslovenska" },
                    { 2, "Maribor", "Ljubljanska ulica 5", "UKC Maribor – Center za transfuzijsko medicino", "Stavba B, 1. nadstropje", "Podravska" },
                    { 3, "Celje", "Oblakova ulica 5", "Splošna bolnišnica Celje – Oddelek za transfuzijo", null, "Savinjska" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Admin_TK_Uporabnik",
                table: "Admin",
                column: "TK_Uporabnik",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Darovanje_potrdil_zdravnik",
                table: "Darovanje",
                column: "potrdil_zdravnik");

            migrationBuilder.CreateIndex(
                name: "IX_Darovanje_TK_Krvodajalec",
                table: "Darovanje",
                column: "TK_Krvodajalec");

            migrationBuilder.CreateIndex(
                name: "IX_Darovanje_TK_Termin",
                table: "Darovanje",
                column: "TK_Termin");

            migrationBuilder.CreateIndex(
                name: "IX_Krvodajalec_TK_Uporabnik",
                table: "Krvodajalec",
                column: "TK_Uporabnik",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Obvestilo_TK_Termin",
                table: "Obvestilo",
                column: "TK_Termin");

            migrationBuilder.CreateIndex(
                name: "IX_Obvestilo_TK_Uporabnik",
                table: "Obvestilo",
                column: "TK_Uporabnik");

            migrationBuilder.CreateIndex(
                name: "IX_Termin_TK_Lokacija_darovanja",
                table: "Termin",
                column: "TK_Lokacija_darovanja");

            migrationBuilder.CreateIndex(
                name: "IX_Termin_TK_Zdravnik",
                table: "Termin",
                column: "TK_Zdravnik");

            migrationBuilder.CreateIndex(
                name: "IX_Uporabnik_email",
                table: "Uporabnik",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Zdravnik_st_licence",
                table: "Zdravnik",
                column: "st_licence",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Zdravnik_TK_Uporabnik",
                table: "Zdravnik",
                column: "TK_Uporabnik",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Zdravstveni_pregled_TK_Darovanje",
                table: "Zdravstveni_pregled",
                column: "TK_Darovanje",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Zdravstveni_pregled_TK_Zdravnik",
                table: "Zdravstveni_pregled",
                column: "TK_Zdravnik");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Admin");

            migrationBuilder.DropTable(
                name: "Obvestilo");

            migrationBuilder.DropTable(
                name: "Zdravstveni_pregled");

            migrationBuilder.DropTable(
                name: "Darovanje");

            migrationBuilder.DropTable(
                name: "Krvodajalec");

            migrationBuilder.DropTable(
                name: "Termin");

            migrationBuilder.DropTable(
                name: "Lokacija_darovanja");

            migrationBuilder.DropTable(
                name: "Zdravnik");

            migrationBuilder.DropTable(
                name: "Uporabnik");
        }
    }
}
