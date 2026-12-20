
namespace Krvko_API.Dtos;
 
// #19 Kar zdravnik vidi o rezervaciji na svojem terminu
public record RezervacijaPregledDto(
    int DarovanjeId,
    int KrvodajalecId,
    string Ime,
    string Priimek,
    string? KrvnaSkupina,
    string Status,
    bool Potrjena,
    DateTime? PotrjenoOb);
 