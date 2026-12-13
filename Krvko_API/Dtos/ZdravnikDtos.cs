using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

// Kar API vrne o zdravniku
public record ZdravnikDto(
    int Id,
    int UporabnikId,
    string Email,
    string Ime,
    string Priimek,
    string StLicence
);

// #6 Dodajanje zdravnika (admin) – ustvari se tudi uporabniški račun za prijavo
public record ZdravnikUstvariDto(
    [Required(ErrorMessage = "E-pošta je obvezna."), EmailAddress(ErrorMessage = "E-pošta ni veljavna."), MaxLength(100)]
    string Email,

    [Required(ErrorMessage = "Geslo je obvezno."), RegularExpression(Pravila.GesloRegex, ErrorMessage = Pravila.GesloNapaka)]
    string Geslo,

    [Required(ErrorMessage = "Ime je obvezno."), MaxLength(50)]
    string Ime,

    [Required(ErrorMessage = "Priimek je obvezen."), MaxLength(50)]
    string Priimek,

    [Required(ErrorMessage = "Številka licence je obvezna."), MaxLength(30)]
    string StLicence
);

// #7 Urejanje zdravnika (admin) – tudi e-pošta (pogoj: "Preveri s spremembo imena in e-pošte")
public record ZdravnikUrediDto(
    [Required(ErrorMessage = "E-pošta je obvezna."), EmailAddress(ErrorMessage = "E-pošta ni veljavna."), MaxLength(100)]
    string Email,

    [Required(ErrorMessage = "Ime je obvezno."), MaxLength(50)]
    string Ime,

    [Required(ErrorMessage = "Priimek je obvezen."), MaxLength(50)]
    string Priimek,

    [Required(ErrorMessage = "Številka licence je obvezna."), MaxLength(30)]
    string StLicence
);
