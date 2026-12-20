using System.Diagnostics.CodeAnalysis;

namespace Krvko_API.Migrations;

// Migracije je samodejno ustvaril Entity Framework (ukaz "dotnet ef migrations add").
// To ni naša koda in je ni smiselno testirati, zato jo izključimo iz merjenja pokritosti kode.
// POZOR: ko dodate novo migracijo, tukaj dodajte še eno vrstico z njenim imenom razreda.
[ExcludeFromCodeCoverage]
partial class ZacetnaShema { }

[ExcludeFromCodeCoverage]
partial class ZapisNovegaDarovanja { }

[ExcludeFromCodeCoverage]
partial class KrvkoDbContextModelSnapshot { }

[ExcludeFromCodeCoverage]
partial class DodajLokacijeKrvodajalcemInZdravnikom { }

[ExcludeFromCodeCoverage]
partial class DodajPotrjenoObInKonkurencnost { }

[ExcludeFromCodeCoverage]
partial class OdpovedTermina { }

[ExcludeFromCodeCoverage]
partial class DodajNujniVpoklic { }
