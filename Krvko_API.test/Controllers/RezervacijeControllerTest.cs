using System.Security.Claims;
using Krvko_API.Controllers;
using Krvko_API.Data;
using Microsoft.AspNetCore.Http;
using Krvko_API.Dtos;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Models;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #18 Odjava termina in #19 Potrditev termina krvodajalca
[TestClass]
public class RezervacijeControllerTests
{
    private KrvkoDbContext _db = null!;
    private RezervacijeController _controller = null!;
    private Krvodajalec _ana = null!;
    private Krvodajalec _bor = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new RezervacijeController(_db));
        _ana = DodajKrvodajalca(_db);
        _bor = DodajKrvodajalca(_db, "bor@krvko.si", "Bor");
        Prijavi(_controller, _ana);
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    // Ponaredimo prijavo: v "žeton" damo id uporabnika
    private static void Prijavi(ControllerBase controller, Krvodajalec k)
        => controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim("sub", k.UporabnikId.ToString()) }, "test"));

    private static Termin NovTermin(KrvkoDbContext db, int prostaMesta, DateTime? kdaj = null)
        => DodajTermin(db, DodajZdravnika(db), DodajLokacijo(db),
            kdaj ?? DateTime.UtcNow.AddDays(7), prostaMesta);

    private static Darovanje DodajDarovanje(KrvkoDbContext db, Termin termin, Krvodajalec k,
        string status = StatusiDarovanja.Rezervirano)
    {
        var d = new Darovanje { KrvodajalecId = k.Id, TerminId = termin.Id, Status = status };
        db.Darovanja.Add(d);
        db.SaveChanges();
        return d;
    }

    [TestMethod]
    public async Task Test_Odjavi_LastenTermin_TerminPostaneProst()
    {
        var termin = NovTermin(_db, 3);
        var darovanje = DodajDarovanje(_db, termin, _ana);

        var rezultat = await _controller.Odjavi(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status204NoContent, Status(rezultat));
        Assert.AreEqual(StatusiDarovanja.Preklicano, darovanje.Status);
        Assert.AreEqual(4, termin.ProstaMesta);
    }

    [TestMethod]
    public async Task Test_Odjavi_TujTermin_Zavrne()
    {
        var termin = NovTermin(_db, 3);
        var tuje = DodajDarovanje(_db, termin, _bor);

        var rezultat = await _controller.Odjavi(tuje.Id);

        Assert.AreEqual(StatusCodes.Status403Forbidden, Status(rezultat));
        Assert.AreEqual(StatusiDarovanja.Rezervirano, tuje.Status);
        Assert.AreEqual(3, termin.ProstaMesta);
    }

    [TestMethod]
    public async Task Test_Odjavi_ZeOdjavljenTermin_Zavrne()
    {
        var termin = NovTermin(_db, 3);
        var darovanje = DodajDarovanje(_db, termin, _ana);
        await _controller.Odjavi(darovanje.Id);

        var rezultat = await _controller.Odjavi(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat));
        Assert.AreEqual(4, termin.ProstaMesta);   // mesto se ne sme vrniti dvakrat
    }

    [TestMethod]
    public async Task Test_Odjavi_NeobstojecaRezervacija_Vrne404()
    {
        var rezultat = await _controller.Odjavi(999);

        Assert.AreEqual(StatusCodes.Status404NotFound, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_Odjavi_OpravljenoDarovanje_Zavrne()
    {
        var termin = NovTermin(_db, 3);
        var darovanje = DodajDarovanje(_db, termin, _ana, StatusiDarovanja.Opravljeno);

        var rezultat = await _controller.Odjavi(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat));
        Assert.AreEqual(StatusiDarovanja.Opravljeno, darovanje.Status);
        Assert.AreEqual(3, termin.ProstaMesta);
    }

    [TestMethod]
    public async Task Test_Odjavi_PreteklTermin_Zavrne()
    {
        var termin = NovTermin(_db, 3, DateTime.UtcNow.AddDays(-1));
        var darovanje = DodajDarovanje(_db, termin, _ana);

        var rezultat = await _controller.Odjavi(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat));
        Assert.AreEqual(StatusiDarovanja.Rezervirano, darovanje.Status);
    }

    [TestMethod]
    public async Task Test_Odjavi_SproscenoMestoSeLahkoZnovaRezervira()
    {
        // Poln termin: Ana ima edino mesto, Bor ga ne more dobiti
        var termin = NovTermin(_db, 0);
        var darovanje = DodajDarovanje(_db, termin, _ana);
        var termini = Pripravi(new TerminiController(_db));
        Prijavi(termini, _bor);
        Assert.AreEqual(StatusCodes.Status409Conflict, Status(await termini.Rezerviraj(termin.Id)));

        await _controller.Odjavi(darovanje.Id);   // Ana se odjavi

        Assert.AreEqual(StatusCodes.Status201Created, Status(await termini.Rezerviraj(termin.Id)));
        Assert.AreEqual(0, termin.ProstaMesta);
    }

    [TestMethod]
    public async Task Test_Odjavi_DvojnaHkratnaOdjava_MestoSeVrneSamEnkrat()
    {
        // Dva konteksta nad ISTO bazo = dva hkratna zahtevka
        var options = new DbContextOptionsBuilder<KrvkoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var db1 = new KrvkoDbContext(options);
        using var db2 = new KrvkoDbContext(options);

        var ana = DodajKrvodajalca(db1, "ana2@krvko.si");
        var termin = NovTermin(db1, 3);
        var darovanje = DodajDarovanje(db1, termin, ana);

        var prvi = Pripravi(new RezervacijeController(db1));
        var drugi = Pripravi(new RezervacijeController(db2));
        Prijavi(prvi, ana);
        Prijavi(drugi, ana);

        // Drugi zahtevek prebere rezervacijo in termin, še preden prvi shrani
        await db2.Darovanja.FindAsync(darovanje.Id);
        await db2.Termini.FindAsync(termin.Id);

        var rezultat1 = await prvi.Odjavi(darovanje.Id);
        var rezultat2 = await drugi.Odjavi(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status204NoContent, Status(rezultat1));
        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat2));

        using var db3 = new KrvkoDbContext(options);
        Assert.AreEqual(4, (await db3.Termini.FindAsync(termin.Id))!.ProstaMesta);
    }

    // ---------- #19 Potrditev termina krvodajalca (zdravnik) ----------

    private static void PrijaviZdravnika(ControllerBase controller, Zdravnik z)
        => controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim("sub", z.UporabnikId.ToString()) }, "test"));

    // Termin, ki ga vodi podani zdravnik, in Anina rezervacija nanj
    private (Zdravnik zdravnik, Darovanje darovanje) RezervacijaZdravnika(
        string status = StatusiDarovanja.Rezervirano, DateTime? kdaj = null)
    {
        var zdravnik = DodajZdravnika(_db);
        var termin = DodajTermin(_db, zdravnik, DodajLokacijo(_db), kdaj ?? DateTime.UtcNow.AddDays(7), 3);
        return (zdravnik, DodajDarovanje(_db, termin, _ana, status));
    }

    [TestMethod]
    public async Task Test_Potrdi_NepotrjenaRezervacija_Potrdi()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika();
        PrijaviZdravnika(_controller, zdravnik);

        var rezultat = await _controller.Potrdi(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status200OK, Status(rezultat));
        Assert.IsNotNull(darovanje.PotrjenoOb);
        var dto = Vsebina(rezultat);
        Assert.IsTrue(dto.Potrjena);
        Assert.AreEqual(_ana.Id, dto.KrvodajalecId);
    }

    [TestMethod]
    public async Task Test_Potrdi_ZePotrjenaRezervacija_Zavrne()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika();
        PrijaviZdravnika(_controller, zdravnik);
        await _controller.Potrdi(darovanje.Id);
        var cas = darovanje.PotrjenoOb;

        var rezultat = await _controller.Potrdi(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat));
        Assert.AreEqual(cas, darovanje.PotrjenoOb);   // čas potrditve se ne spremeni
    }

    [TestMethod]
    public async Task Test_Potrdi_TujaRezervacija_Zavrne()
    {
        var (_, darovanje) = RezervacijaZdravnika();
        var drugi = DodajZdravnika(_db, "drugi@krvko.si", "LIC-2");
        PrijaviZdravnika(_controller, drugi);

        var rezultat = await _controller.Potrdi(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status403Forbidden, Status(rezultat));
        Assert.IsNull(darovanje.PotrjenoOb);
    }

    [TestMethod]
    public async Task Test_Potrdi_NeobstojecaRezervacija_Vrne404()
    {
        PrijaviZdravnika(_controller, DodajZdravnika(_db));

        var rezultat = await _controller.Potrdi(999);

        Assert.AreEqual(StatusCodes.Status404NotFound, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_Potrdi_OdjavljenaRezervacija_Zavrne()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika(StatusiDarovanja.Preklicano);
        PrijaviZdravnika(_controller, zdravnik);

        var rezultat = await _controller.Potrdi(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat));
        Assert.IsNull(darovanje.PotrjenoOb);
    }

    [TestMethod]
    public async Task Test_Potrdi_PreteklTermin_Zavrne()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika(kdaj: DateTime.UtcNow.AddDays(-1));
        PrijaviZdravnika(_controller, zdravnik);

        var rezultat = await _controller.Potrdi(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat));
    }

    // ---------- #20 Pregled in vnos zdravstvenega pregleda (zdravnik) ----------

    private static ZdravstveniPregledVnosDto Vnos(bool primeren = true, string? opombe = null) =>
        new(primeren, 145.0m, "120/80", 80.5m, opombe);

    [TestMethod]
    public async Task Test_VnesiPregled_Primeren_Shrani()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika();
        PrijaviZdravnika(_controller, zdravnik);

        var rezultat = await _controller.VnesiPregled(darovanje.Id, Vnos());

        Assert.AreEqual(StatusCodes.Status201Created, Status(rezultat));
        var pregled = _db.ZdravstveniPregledi.Single();
        Assert.IsTrue(pregled.Primeren);
        Assert.AreEqual(darovanje.Id, pregled.DarovanjeId);
        Assert.AreEqual(zdravnik.Id, pregled.ZdravnikId);
        Assert.AreEqual(145.0m, pregled.Hemoglobin);
    }

    [TestMethod]
    public async Task Test_VnesiPregled_NeprimerenZRazlogom_Shrani()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika();
        PrijaviZdravnika(_controller, zdravnik);

        var rezultat = await _controller.VnesiPregled(darovanje.Id, Vnos(false, "Prenizek hemoglobin"));

        Assert.AreEqual(StatusCodes.Status201Created, Status(rezultat));
        var pregled = _db.ZdravstveniPregledi.Single();
        Assert.IsFalse(pregled.Primeren);
        Assert.AreEqual("Prenizek hemoglobin", pregled.Opombe);
    }

    [TestMethod]
    public async Task Test_VnesiPregled_NeprimerenBrezRazloga_Zavrne()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika();
        PrijaviZdravnika(_controller, zdravnik);

        var rezultat = await _controller.VnesiPregled(darovanje.Id, Vnos(false, "  "));

        Assert.AreEqual(StatusCodes.Status400BadRequest, Status(rezultat));
        Assert.AreEqual(0, _db.ZdravstveniPregledi.Count());
    }

    [TestMethod]
    public async Task Test_VnesiPregled_OdjavljenaRezervacija_Zavrne()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika(StatusiDarovanja.Preklicano);
        PrijaviZdravnika(_controller, zdravnik);

        var rezultat = await _controller.VnesiPregled(darovanje.Id, Vnos());

        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat));
        Assert.AreEqual(0, _db.ZdravstveniPregledi.Count());
    }

    [TestMethod]
    public async Task Test_VnesiPregled_NeobstojecaRezervacija_Vrne404()
    {
        PrijaviZdravnika(_controller, DodajZdravnika(_db));

        var rezultat = await _controller.VnesiPregled(999, Vnos());

        Assert.AreEqual(StatusCodes.Status404NotFound, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_VnesiPregled_TujTermin_Zavrne()
    {
        var (_, darovanje) = RezervacijaZdravnika();
        PrijaviZdravnika(_controller, DodajZdravnika(_db, "drugi@krvko.si", "LIC-2"));

        var rezultat = await _controller.VnesiPregled(darovanje.Id, Vnos());

        Assert.AreEqual(StatusCodes.Status403Forbidden, Status(rezultat));
        Assert.AreEqual(0, _db.ZdravstveniPregledi.Count());
    }

    [TestMethod]
    public async Task Test_VnesiPregled_ZeVnesen_Zavrne()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika();
        PrijaviZdravnika(_controller, zdravnik);
        await _controller.VnesiPregled(darovanje.Id, Vnos());

        var rezultat = await _controller.VnesiPregled(darovanje.Id, Vnos(false, "Premalo spanja"));

        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat));
        Assert.AreEqual(1, _db.ZdravstveniPregledi.Count());
        Assert.IsTrue(_db.ZdravstveniPregledi.Single().Primeren);   // prvi vnos ostane
    }

    [TestMethod]
    public async Task Test_Pregled_ShranjenPregled_VrneVnesenePodatke()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika();
        PrijaviZdravnika(_controller, zdravnik);
        await _controller.VnesiPregled(darovanje.Id, Vnos(false, "Prenizek hemoglobin"));

        var rezultat = await _controller.Pregled(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status200OK, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.IsFalse(dto.Primeren);
        Assert.AreEqual("Prenizek hemoglobin", dto.Opombe);
        Assert.AreEqual("120/80", dto.KrvniTlak);
        Assert.AreEqual(_ana.Id, dto.KrvodajalecId);
    }

    [TestMethod]
    public async Task Test_Pregled_BrezVnosa_Vrne404()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika();
        PrijaviZdravnika(_controller, zdravnik);

        var rezultat = await _controller.Pregled(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status404NotFound, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_Pregled_TujTermin_Zavrne()
    {
        var (zdravnik, darovanje) = RezervacijaZdravnika();
        PrijaviZdravnika(_controller, zdravnik);
        await _controller.VnesiPregled(darovanje.Id, Vnos());
        PrijaviZdravnika(_controller, DodajZdravnika(_db, "drugi@krvko.si", "LIC-2"));

        var rezultat = await _controller.Pregled(darovanje.Id);

        Assert.AreEqual(StatusCodes.Status403Forbidden, Status(rezultat));
    }
}