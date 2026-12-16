using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Models;

namespace Krvko_API.Skupno;

// Majhne pomožne funkcije, ki jih uporablja več controllerjev.
// Zbrane na enem mestu, da se pravilo spremeni samo enkrat.
public static class Pomocniki
{
    // PasswordHasher je vgrajen v ASP.NET (ni treba nameščati paketa).
    // Gesla NIKOLI ne shranjujemo v čisti obliki – shranimo samo "hash"
    // (enosmerno zakodirano obliko, iz katere gesla ni mogoče dobiti nazaj).
    private static readonly PasswordHasher<Uporabnik> _hasher = new();

    public static string ZakodirajGeslo(Uporabnik uporabnik, string geslo)
        => _hasher.HashPassword(uporabnik, geslo);

    public static bool PreveriGeslo(Uporabnik uporabnik, string geslo)
        => _hasher.VerifyHashedPassword(uporabnik, uporabnik.GesloHash, geslo)
           != PasswordVerificationResult.Failed;

    // E-pošto poenotimo (brez presledkov, male črke), da "Ana@X.si" in "ana@x.si" štejeta kot isti naslov
    public static string NormalizirajEmail(string email)
        => email.Trim().ToLowerInvariant();

    public static int? IdUporabnika(ClaimsPrincipal uporabnik)
        => int.TryParse(uporabnik.FindFirst(ZetonPolja.UporabnikId)?.Value, out var id) ? id : null;

    public static DateOnly Danes() => DateOnly.FromDateTime(DateTime.UtcNow);

    // Starost v dopolnjenih letih na današnji dan
    public static int IzracunajStarost(DateOnly datumRojstva)
    {
        var danes = DateOnly.FromDateTime(DateTime.UtcNow);
        int starost = danes.Year - datumRojstva.Year;
        if (datumRojstva > danes.AddYears(-starost))
            starost--;   // rojstni dan letos še ni bil
        return starost;
    }
}
