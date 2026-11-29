using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

// Kar API vrne o krvodajalcu
public record KrvodajalecDto(
    int Id,
    int UporabnikId,
    string Email,
    string Ime,
    string Priimek,
    string KrvnaSkupina,
    string Telefon
);

// #3 Izbira / vnos krvne skupine
public record KrvnaSkupinaDto(
    [Required(ErrorMessage = "Krvna skupina je obvezna."),
     AllowedValues("A+", "A-", "B+", "B-", "AB+", "AB-", "0+", "0-", ErrorMessage = "Krvna skupina mora biti ena od: A+, A-, B+, B-, AB+, AB-, 0+, 0-.")]
    string KrvnaSkupina
);

// #5 Sprememba kontaktne številke
public record TelefonDto(
    [Required(ErrorMessage = "Telefon je obvezen."), MaxLength(20),
     RegularExpression(@"^\+?[0-9 ]{6,20}$", ErrorMessage = "Telefon lahko vsebuje samo številke, presledke in + na začetku.")]
    string Telefon
);
