using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

public record NujniVpoklicUstvariDto(
    [Required(ErrorMessage = "Krvna skupina je obvezna."),
     AllowedValues("A+", "A-", "B+", "B-", "AB+", "AB-", "0+", "0-", ErrorMessage = Pravila.KrvnaSkupinaNapaka)]
    string KrvnaSkupina,

    [Required(ErrorMessage = "Sporočilo je obvezno."), MaxLength(400, ErrorMessage = "Sporočilo je lahko dolgo največ 400 znakov.")]
    string Sporocilo
);

public record NujniVpoklicDto(
    int Id,
    string KrvnaSkupina,
    string Sporocilo,
    DateTime UstvarjenOb,
    DateTime? ZakljucenOb,
    bool Aktiven,
    int ObvescenihKrvodajalcev
);
