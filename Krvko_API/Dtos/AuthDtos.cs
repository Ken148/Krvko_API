using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

// DTO = "Data Transfer Object": oblika podatkov, ki jih API sprejme ali vrne.
// Modelov ne vračamo direktno, ker:
//  1) bi poslali tudi GesloHash (varnostna luknja),
//  2) imajo modeli povezave v krog (Uporabnik → Krvodajalec → Uporabnik ...), JSON bi se zataknil.
// Atributi ([Required], [EmailAddress] ...) poskrbijo za preverjanje: če podatki niso
// pravilni, ASP.NET sam vrne 400 Bad Request, še preden pride do naše kode.

// #1 Registracija krvodajalca – kar pošlje odjemalec
public record RegistracijaDto(
    [Required(ErrorMessage = "E-pošta je obvezna."), EmailAddress(ErrorMessage = "E-pošta ni veljavna."), MaxLength(100)]
    string Email,

    [Required(ErrorMessage = "Geslo je obvezno."), RegularExpression(Pravila.GesloRegex, ErrorMessage = Pravila.GesloNapaka)]
    string Geslo,

    [Required(ErrorMessage = "Ime je obvezno."), MaxLength(50)]
    string Ime,

    [Required(ErrorMessage = "Priimek je obvezen."), MaxLength(50)]
    string Priimek,

    [Required(ErrorMessage = "Telefon je obvezen."), RegularExpression(Pravila.TelefonRegex, ErrorMessage = Pravila.TelefonNapaka)]
    string Telefon,

    [Required(ErrorMessage = "Spol je obvezen."), AllowedValues("M", "Z", ErrorMessage = Pravila.SpolNapaka)]
    string Spol,

    [Required(ErrorMessage = "Datum rojstva je obvezen.")]
    DateOnly? DatumRojstva,

    // Neobvezno – krvodajalec jo lahko vnese pozneje (#3). Preverimo jo v controllerju.
    string? KrvnaSkupina
);

// #2 Prijava – kar pošlje odjemalec (e-pošta služi kot uporabniško ime)
public record PrijavaDto(
    [Required(ErrorMessage = "E-pošta je obvezna."), EmailAddress(ErrorMessage = "E-pošta ni veljavna.")]
    string Email,

    [Required(ErrorMessage = "Geslo je obvezno.")]
    string Geslo
);

// Kar API vrne po uspešni registraciji ali prijavi
public record PrijavljenUporabnikDto(
    int UporabnikId,
    string Email,
    string Vloga,          // "krvodajalec", "zdravnik", "admin" ali "brez vloge"
    int? KrvodajalecId,    // izpolnjeno samo, če je uporabnik krvodajalec
    int? ZdravnikId,       // izpolnjeno samo, če je uporabnik zdravnik
    string? Ime,
    string? Priimek,
    string Zeton           // JWT žeton – odjemalec ga pošilja v glavi "Authorization: Bearer <žeton>"
);
