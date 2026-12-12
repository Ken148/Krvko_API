using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

// Kar API vrne v seznamu lokacij (#9 iskanje)
public record LokacijaDto(
    int Id,
    string Naziv,
    string Naslov,
    string Mesto,
    string? Regija,
    string? Prostor
);

// Kratek prikaz termina znotraj podrobnosti lokacije
public record TerminKratkoDto(
    int Id,
    DateTime DatumCas,
    int ProstaMesta,
    string Zdravnik
);

// #10 Prikaz podrobnosti lokacije – vse o lokaciji + prihodnji termini
public record LokacijaPodrobnostiDto(
    int Id,
    string Naziv,
    string Naslov,
    string Mesto,
    string? Regija,
    string? Prostor,
    int SteviloPrihodnjihTerminov,
    List<TerminKratkoDto> PrihodnjiTermini
);

// Dodajanje in urejanje lokacije (admin) – potrebno, da imamo kaj iskati
public record LokacijaUstvariDto(
    [Required(ErrorMessage = "Naziv je obvezen."), MaxLength(150)]
    string Naziv,

    [Required(ErrorMessage = "Naslov je obvezen."), MaxLength(150)]
    string Naslov,

    [Required(ErrorMessage = "Mesto je obvezno."), MaxLength(100)]
    string Mesto,

    [MaxLength(100)]
    string? Regija,

    [MaxLength(100)]
    string? Prostor
);
