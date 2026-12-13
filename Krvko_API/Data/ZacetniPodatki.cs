using Krvko_API.Skupno;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Data;

// Ob zagonu API-ja poskrbi, da obstaja vsaj en administrator.
// Brez njega nihče ne bi mogel dodajati zdravnikov (#6) ali urejati krvodajalcev (#8).
//
// E-pošta in geslo se preberejo iz konfiguracije (razdelek "Admin"):
//  - lokalno: appsettings.Development.json
//  - v cevovodu: okoljski spremenljivki Admin__Email in Admin__Geslo
//  - v Azure: nastavitvi Web Appa Admin__Email in Admin__Geslo (geslo NI v kodi!)
public static class ZacetniPodatki
{
    public static async Task UstvariAdminaCeNeObstajaAsync(KrvkoDbContext db, IConfiguration konfiguracija, ILogger logger)
    {
        var email = konfiguracija["Admin:Email"];
        var geslo = konfiguracija["Admin:Geslo"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(geslo))
        {
            logger.LogWarning("Admin:Email ali Admin:Geslo ni nastavljen – začetni administrator ni bil ustvarjen.");
            return;
        }

        email = Pomocniki.NormalizirajEmail(email);

        // Če uporabnik s to e-pošto že obstaja, ne naredimo ničesar (ne podvajamo)
        if (await db.Uporabniki.AnyAsync(u => u.Email == email))
            return;

        var uporabnik = new Uporabnik { Email = email, UstvarjenOb = DateTime.UtcNow, Aktiven = true };
        uporabnik.GesloHash = Pomocniki.ZakodirajGeslo(uporabnik, geslo);

        db.Admini.Add(new Admin { Ime = "Sistemski", Priimek = "Administrator", Uporabnik = uporabnik });
        await db.SaveChangesAsync();

        logger.LogInformation("Ustvarjen začetni administrator {Email}.", email);
    }
}
