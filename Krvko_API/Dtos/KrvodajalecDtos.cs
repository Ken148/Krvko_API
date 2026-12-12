using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

// Kar API vrne o krvodajalcu
public record KrvodajalecDto(
    int Id,
    int UporabnikId,
    string Email,
    bool Aktiven,
    string Ime,
    string Priimek,
    string? KrvnaSkupina,
    string Telefon,
    string Spol,
    DateOnly DatumRojstva
);

// #3 Izbira / vnos krvne skupine
public record KrvnaSkupinaDto(
    [Required(ErrorMessage = "Krvna skupina je obvezna."),
     AllowedValues("A+", "A-", "B+", "B-", "AB+", "AB-", "0+", "0-", ErrorMessage = Pravila.KrvnaSkupinaNapaka)]
    string KrvnaSkupina
);

// #5 Sprememba kontaktne številke
public record TelefonDto(
    [Required(ErrorMessage = "Telefon je obvezen."), RegularExpression(Pravila.TelefonRegex, ErrorMessage = Pravila.TelefonNapaka)]
    string Telefon
);

// #8 Urejanje krvodajalca (admin) – vsi osebni podatki naenkrat
public record KrvodajalecUrediDto(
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

    // Neobvezno – null pomeni "krvna skupina še ni znana"
    string? KrvnaSkupina
);

// #8 Aktivacija / deaktivacija računa krvodajalca (admin)
public record StatusRacunaDto(
    [Required(ErrorMessage = "Polje 'aktiven' je obvezno.")]
    bool? Aktiven
);
