
namespace Krvko_API.Dtos;

// #16 Potrditev rezervacije
public record RezervacijaDto(int DarovanjeId, int TerminId, DateTime DatumCasDogodka, string Status);