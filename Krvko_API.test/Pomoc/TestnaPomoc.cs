using System.Security.Claims;
using Krvko_API.Data;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Models;

namespace Krvko_API.test.Pomoc;

// Skupne pomožne metode za vse enotske teste.
public static class TestnaPomoc
{
    public const string Geslo = "Geslo123";

    // Nastavitve in storitev za žetone (JWT), enake kot v API-ju, le s testnim ključem
    public static readonly JwtNastavitve TestneJwtNastavitve = new()
    {
        Kljuc = "testni-kljuc-za-enotske-teste-1234567890",
        Izdajatelj = "Krvko",
        Obcinstvo = "Krvko",
        TrajanjeUr = 1
    };

    public static ZetonStoritev TestniZeton() => new(TestneJwtNastavitve);

    // Ustvari NOVO, prazno bazo v pomnilniku (InMemory).
    // Vsak test dobi svojo bazo z unikatnim imenom, zato se testi med seboj ne motijo
    // in lahko tečejo vzporedno. MySQL ni potreben – testi so hitri.
    public static KrvkoDbContext UstvariBazo()
    {
        var options = new DbContextOptionsBuilder<KrvkoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new KrvkoDbContext(options);
    }

    // Controllerju nastavi "HTTP kontekst", kot bi ga imel med pravo zahtevo.
    // Potrebno je za metode, kot je ValidationProblem(), ki oblikujejo odgovor z napakami.
    public static T Pripravi<T>(T controller) where T : ControllerBase
    {
        var storitve = new ServiceCollection();
        storitve.AddControllers();
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { RequestServices = storitve.BuildServiceProvider() }
        };
        return controller;
    }

    public static T Prijavi<T>(T controller, int uporabnikId, string vloga) where T : ControllerBase
    {
        var identiteta = new ClaimsIdentity(new[]
        {
            new Claim(ZetonPolja.UporabnikId, uporabnikId.ToString()),
            new Claim(ZetonPolja.Vloga, vloga)
        }, "Test", ZetonPolja.Email, ZetonPolja.Vloga);

        controller.ControllerContext.HttpContext.User = new ClaimsPrincipal(identiteta);
        return controller;
    }

    // Statusna koda odgovora controllerja (200, 201, 204, 400, 401, 403, 404, 409 ...)
    public static int? Status(IActionResult? rezultat)
        => (rezultat as IStatusCodeActionResult)?.StatusCode;

    public static int? Status<T>(ActionResult<T> rezultat)
        => Status(rezultat.Result);

    // Podatki (telo) odgovora, npr. DTO, ki ga je vrnil Ok(...) ali CreatedAtAction(...)
    public static T Vsebina<T>(ActionResult<T> rezultat)
        => (T)((ObjectResult)rezultat.Result!).Value!;

    // ---------- Priprava testnih podatkov ----------

    public static Uporabnik NovUporabnik(string email, bool aktiven = true)
    {
        var u = new Uporabnik { Email = email, UstvarjenOb = DateTime.UtcNow, Aktiven = aktiven };
        u.GesloHash = Pomocniki.ZakodirajGeslo(u, Geslo);
        return u;
    }

    public static Krvodajalec DodajKrvodajalca(KrvkoDbContext db, string email = "ana@krvko.si",
        string ime = "Ana", string priimek = "Novak", string? krvnaSkupina = "A+", bool aktiven = true)
    {
        var k = new Krvodajalec
        {
            Ime = ime,
            Priimek = priimek,
            Telefon = "+386 40 123 456",
            Spol = "Z",
            DatumRojstva = new DateOnly(1995, 4, 12),
            KrvnaSkupina = krvnaSkupina,
            Uporabnik = NovUporabnik(email, aktiven)
        };
        db.Krvodajalci.Add(k);
        db.SaveChanges();
        return k;
    }

    public static Zdravnik DodajZdravnika(KrvkoDbContext db, string email = "zdravnik@krvko.si",
        string licenca = "LIC-1")
    {
        var z = new Zdravnik
        {
            Ime = "Marko",
            Priimek = "Zupan",
            StLicence = licenca,
            Uporabnik = NovUporabnik(email)
        };
        db.Zdravniki.Add(z);
        db.SaveChanges();
        return z;
    }

    public static LokacijaDarovanja DodajLokacijo(KrvkoDbContext db, string naziv = "ZTM Ljubljana",
        string mesto = "Ljubljana", string? regija = "Osrednjeslovenska")
    {
        var l = new LokacijaDarovanja
        {
            Naziv = naziv,
            Naslov = "Šlajmerjeva ulica 6",
            Mesto = mesto,
            Regija = regija,
            Prostor = "Pritličje"
        };
        db.Lokacije.Add(l);
        db.SaveChanges();
        return l;
    }

    public static Termin DodajTermin(KrvkoDbContext db, Zdravnik zdravnik, LokacijaDarovanja lokacija,
        DateTime kdaj, int prostaMesta = 10)
    {
        var t = new Termin
        {
            Zdravnik = zdravnik,
            LokacijaDarovanja = lokacija,
            DatumCasDogodka = kdaj,
            ProstaMesta = prostaMesta
        };
        db.Termini.Add(t);
        db.SaveChanges();
        return t;
    }
}
