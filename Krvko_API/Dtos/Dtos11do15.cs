using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

// #11 Izbira lokacije darovanja
public record IzbiraLokacijeDto(
    [Required(ErrorMessage = "Lokacija je obvezna.")] int? LokacijaId);

// #11 Aktivacija / deaktivacija lokacije (admin)
public record LokacijaStatusDto(
    [Required(ErrorMessage = "Status je obvezen.")] bool? Aktivna);

// #13 Dodajanje urnika (zdravnik)
public record UrnikUstvariDto(
    [Required(ErrorMessage = "Lokacija je obvezna.")] int? LokacijaId,
    [Required(ErrorMessage = "Začetek je obvezen.")] DateTime? Od,
    [Required(ErrorMessage = "Konec je obvezen.")] DateTime? Do,
    [Range(10, 240, ErrorMessage = "Trajanje termina mora biti med 10 in 240 minut.")] int TrajanjeMinut,
    [Range(1, 50, ErrorMessage = "Število mest na termin mora biti med 1 in 50.")] int ProstaMesta);

// #13 Sprememba termina (zdravnik)
public record TerminUrediDto(
    [Required(ErrorMessage = "Datum in čas sta obvezna.")] DateTime? DatumCasDogodka,
    [Required(ErrorMessage = "Število prostih mest je obvezno.")]
    [Range(0, 50, ErrorMessage = "Število prostih mest mora biti med 0 in 50.")] int? ProstaMesta);

// #13 Kar API vrne o terminu
public record TerminDto(int Id, int LokacijaDarovanjaId, int ZdravnikId, DateTime DatumCasDogodka, int ProstaMesta,
    bool Odpovedan = false);

// #13 Lokacije, na katerih sme zdravnik upravljati urnike (admin)
public record ZdravnikLokacijeDto(
    [Required(ErrorMessage = "Seznam lokacij je obvezen.")] List<int> LokacijaIds);

// #15 Kar API vrne pri preverjanju pogojev
public record PogojiDarovanjaDto(
    bool Izpolnjuje, int Starost, DateTime? ZadnjeDarovanje,
    DateTime? NaslednjeDarovanjeOd, List<string> Razlogi);