namespace Krvko_API.Dtos;

// Skupna pravila za preverjanje podatkov, da jih ne pišemo na več mestih.
// "const" je potreben, ker atributi ([RegularExpression(...)]) sprejmejo samo konstante.
public static class Pravila
{
    // Geslo: vsaj 8 znakov, vsaj ena črka in vsaj ena številka (pogoj "šibko geslo" pri #1)
    public const string GesloRegex = @"^(?=.*[A-Za-z])(?=.*\d).{8,}$";
    public const string GesloNapaka = "Geslo je prešibko: imeti mora vsaj 8 znakov, vsaj eno črko in vsaj eno številko.";

    // Telefon: številke in presledki, na začetku lahko +, skupaj 6–20 znakov
    public const string TelefonRegex = @"^\+?[0-9 ]{6,20}$";
    public const string TelefonNapaka = "Telefon lahko vsebuje samo številke, presledke in + na začetku (6–20 znakov).";

    public const string KrvnaSkupinaNapaka = "Krvna skupina mora biti ena od: A+, A-, B+, B-, AB+, AB-, 0+, 0-.";
    public const string SpolNapaka = "Spol mora biti 'M' ali 'Z'.";

    // Minimalna starost krvodajalca v Sloveniji
    public const int MinStarost = 18;

    public const int RazmikMeseciMoski = 3;
    public const int RazmikMeseciZenske = 4;
}
