using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Models;
using System.Security.Claims;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #16 Naročanje na termin
[TestClass]
public class TerminiRezervacijeTests
{
    private KrvkoDbContext _db = null!;
    private TerminiController _controller = null!;
    private Krvodajalec _ana = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new TerminiController(_db));
        _ana = DodajKrvodajalca(_db);
        Prijavi(_ana);
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    // Ponaredimo prijavo: v "žeton" damo id uporabnika
    private void Prijavi(Krvodajalec k) => Prijavi(_controller, k);

    private static void Prijavi(TerminiController controller, Krvodajalec k)
        => controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim("sub", k.UporabnikId.ToString()) }, "test"));

    private Termin NovTermin(int prostaMesta)
        => DodajTermin(_db, DodajZdravnika(_db), DodajLokacijo(_db),
            DateTime.UtcNow.AddDays(7), prostaMesta);

    [TestMethod]
    public async Task Test_Rezerviraj_ProstTermin_Uspe()
    {
        var termin = NovTermin(2);

        var rezultat = await _controller.Rezerviraj(termin.Id);

        Assert.AreEqual(StatusCodes.Status201Created, Status(rezultat));
        Assert.AreEqual(1, termin.ProstaMesta);
        var darovanje = _db.Darovanja.Single();
        Assert.AreEqual(_ana.Id, darovanje.KrvodajalecId);
        Assert.AreEqual(StatusiDarovanja.Rezervirano, darovanje.Status);
    }

    [TestMethod]
    public async Task Test_Rezerviraj_ZasedenTermin_Zavrne()
    {
        var termin = NovTermin(0);

        var rezultat = await _controller.Rezerviraj(termin.Id);

        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat));
        Assert.AreEqual(0, _db.Darovanja.Count());
    }

    [TestMethod]
    public async Task Test_Rezerviraj_DvakratIstiTermin_Zavrne()
    {
        var termin = NovTermin(5);
        await _controller.Rezerviraj(termin.Id);

        var rezultat = await _controller.Rezerviraj(termin.Id);

        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat));
        Assert.AreEqual(1, _db.Darovanja.Count());
        Assert.AreEqual(4, termin.ProstaMesta);
    }

    [TestMethod]
    public async Task Test_Rezerviraj_NeobstojecTermin_Vrne404()
    {
        var rezultat = await _controller.Rezerviraj(999);

        Assert.AreEqual(StatusCodes.Status404NotFound, Status(rezultat));
    }

    // ---------- #17 Omejitev zasedenosti terminov ----------

    [TestMethod]
    public async Task Test_Rezerviraj_ZadnjeMesto_UspeInNaslednjiJeZavrnjen()
    {
        var termin = NovTermin(1);
        var bor = DodajKrvodajalca(_db, "bor@krvko.si", "Bor");

        var prvi = await _controller.Rezerviraj(termin.Id);
        Prijavi(bor);
        var drugi = await _controller.Rezerviraj(termin.Id);

        Assert.AreEqual(StatusCodes.Status201Created, Status(prvi));
        Assert.AreEqual(StatusCodes.Status409Conflict, Status(drugi));
        Assert.AreEqual(0, termin.ProstaMesta);
        Assert.AreEqual(1, _db.Darovanja.Count());
    }

    [TestMethod]
    public async Task Test_Rezerviraj_HkratiNaZadnjeMesto_UspeSamoEna()
    {
        // Dva konteksta nad ISTO bazo = dva hkratna zahtevka
        var options = new DbContextOptionsBuilder<KrvkoDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var db1 = new KrvkoDbContext(options);
        using var db2 = new KrvkoDbContext(options);

        var ana = DodajKrvodajalca(db1);
        var bor = DodajKrvodajalca(db1, "bor@krvko.si", "Bor");
        var termin = DodajTermin(db1, DodajZdravnika(db1), DodajLokacijo(db1),
            DateTime.UtcNow.AddDays(7), 1);

        var prvi = Pripravi(new TerminiController(db1));
        var drugi = Pripravi(new TerminiController(db2));
        Prijavi(prvi, ana);
        Prijavi(drugi, bor);

        // Drugi zahtevek prebere termin, še preden prvi shrani (vidi 1 prosto mesto)
        await db2.Termini.FindAsync(termin.Id);

        var rezultat1 = await prvi.Rezerviraj(termin.Id);
        var rezultat2 = await drugi.Rezerviraj(termin.Id);

        Assert.AreEqual(StatusCodes.Status201Created, Status(rezultat1));
        Assert.AreEqual(StatusCodes.Status409Conflict, Status(rezultat2));
        Assert.AreEqual(0, termin.ProstaMesta);
        // Števila darovanj tu ne preverjamo: baza InMemory nima transakcij,
        // zato neuspelega shranjevanja ne razveljavi v celoti (MySQL ga).
    }

    // ---------- #19 Pregled rezervacij na terminu (zdravnik) ----------

    private void PrijaviZdravnika(Zdravnik z)
        => _controller.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim("sub", z.UporabnikId.ToString()) }, "test"));

    [TestMethod]
    public async Task Test_Rezervacije_LastenTermin_VrneSamoAktivne()
    {
        var zdravnik = DodajZdravnika(_db);
        var termin = DodajTermin(_db, zdravnik, DodajLokacijo(_db), DateTime.UtcNow.AddDays(7), 3);
        var bor = DodajKrvodajalca(_db, "bor@krvko.si", "Bor");
        _db.Darovanja.Add(new Darovanje { KrvodajalecId = _ana.Id, TerminId = termin.Id });
        _db.Darovanja.Add(new Darovanje { KrvodajalecId = bor.Id, TerminId = termin.Id, Status = StatusiDarovanja.Preklicano });
        _db.SaveChanges();
        PrijaviZdravnika(zdravnik);

        var rezultat = await _controller.Rezervacije(termin.Id);

        Assert.AreEqual(StatusCodes.Status200OK, Status(rezultat));
        var seznam = Vsebina(rezultat);
        Assert.AreEqual(1, seznam.Count);
        Assert.AreEqual(_ana.Id, seznam[0].KrvodajalecId);
        Assert.IsFalse(seznam[0].Potrjena);
    }

    [TestMethod]
    public async Task Test_Rezervacije_TujTermin_Zavrne()
    {
        var termin = DodajTermin(_db, DodajZdravnika(_db), DodajLokacijo(_db), DateTime.UtcNow.AddDays(7), 3);
        PrijaviZdravnika(DodajZdravnika(_db, "drugi@krvko.si", "LIC-2"));

        var rezultat = await _controller.Rezervacije(termin.Id);

        Assert.AreEqual(StatusCodes.Status403Forbidden, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_Rezervacije_NeobstojecTermin_Vrne404()
    {
        PrijaviZdravnika(DodajZdravnika(_db));

        var rezultat = await _controller.Rezervacije(999);

        Assert.AreEqual(StatusCodes.Status404NotFound, Status(rezultat));
    }
}