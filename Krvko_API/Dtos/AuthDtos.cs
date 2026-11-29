using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

// DTO = "Data Transfer Object": oblika podatkov, ki jih API sprejme ali vrne.
// Modelov ne vračamo direktno, ker:
//  1) bi poslali tudi GesloHash (varnostna luknja),
//  2) imajo modeli povezave v krog (Uporabnik → Krvodajalec → Uporabnik ...), JSON bi se zataknil.
// Atributi ([Required], [EmailAddress] ...) poskrbijo za preverjanje: če podatki niso
// pravilni, ASP.NET sam vrne 400 Bad Request, še preden pride do naše kode.

// #1 Registracija krvodajalca – kar pošlje aplikacija
public record RegistracijaDto(
    [Required(ErrorMessage = "E-pošta je obvezna."), EmailAddress(ErrorMessage = "E-pošta ni veljavna."), MaxLength(100)]
    string Email,

    [Required(ErrorMessage = "Geslo je obvezno."), MinLength(6, ErrorMessage = "Geslo mora imeti vsaj 6 znakov.")]
    string Geslo,

    [Required(ErrorMessage = "Ime je obvezno."), MaxLength(50)]
    string Ime,

    [Required(ErrorMessage = "Priimek je obvezen."), MaxLength(50)]
    string Priimek,

    [Required(ErrorMessage = "Telefon je obvezen."), MaxLength(20),
     RegularExpression(@"^\+?[0-9 ]{6,20}$", ErrorMessage = "Telefon lahko vsebuje samo številke, presledke in + na začetku.")]
    string Telefon,

    // Krvna skupina je v bazi obvezna (enum stolpec), zato jo zahtevamo že ob registraciji.
    // Pozneje jo krvodajalec lahko spremeni (#3).
    [Required(ErrorMessage = "Krvna skupina je obvezna."),
     AllowedValues("A+", "A-", "B+", "B-", "AB+", "AB-", "0+", "0-", ErrorMessage = "Krvna skupina mora biti ena od: A+, A-, B+, B-, AB+, AB-, 0+, 0-.")]
    string KrvnaSkupina
);

// #2 Prijava – kar pošlje aplikacija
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
    string? Ime,
    string? Priimek
);
