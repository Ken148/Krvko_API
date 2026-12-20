using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

[TestClass]
public class ZamenjavaZdravnikaTests
{
    private KrvkoDbContext _db = null!;
    private TerminiController _controller = null!;
    private Zdravnik _stari = null!;
    private Zdravnik _novi = null!;
    private LokacijaDarovanja _lokacija = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new TerminiController(_db));
        _stari = DodajZdravnika(_db);
        _novi = DodajZdravnika(_db, "novi@krvko.si", "LIC-2");
        _novi.Ime = "Petra";
        _novi.Priimek = "Kovač";
        _lokacija = DodajLokacijo(_db);
        _db.ZdravnikLokacije.AddRange(
            new ZdravnikLokacija { ZdravnikId = _stari.Id, LokacijaDarovanjaId = _lokacija.Id },
            new ZdravnikLokacija { ZdravnikId = _novi.Id, LokacijaDarovanjaId = _lokacija.Id });
        _db.SaveChanges();
        Prijavi(_controller, 1, Vloge.Admin);
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    private static DateTime Cez(int dni) => DateTime.UtcNow.Date.AddDays(dni).AddHours(9);

    private Termin PrihodnjiTermin(int dni = 3) => DodajTermin(_db, _stari, _lokacija, Cez(dni), 5);

    private Darovanje Rezervacija(Termin t, Krvodajalec k, string status = StatusiDarovanja.Rezervirano)
    {
        var d = new Darovanje { KrvodajalecId = k.Id, TerminId = t.Id, Status = status };
        _db.Darovanja.Add(d);
        _db.SaveChanges();
        return d;
    }

    private Task<ActionResult<ZamenjavaZdravnikaRezultatDto>> Zamenjaj(int terminId, int zdravnikId)
        => _controller.ZamenjajZdravnika(terminId, new ZamenjavaZdravnikaDto(zdravnikId));

    [TestMethod]
    public async Task Test_Zamenjava_TerminZRezervacijo_ObvestiloUstvarjeno()
    {
        var termin = PrihodnjiTermin();
        var ana = DodajKrvodajalca(_db, "ana@krvko.si");
        Rezervacija(termin, ana);

        var rezultat = await Zamenjaj(termin.Id, _novi.Id);

        Assert.AreEqual(200, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual(_novi.Id, dto.ZdravnikId);
        Assert.AreEqual("Petra Kovač", dto.Zdravnik);
        Assert.AreEqual(1, dto.ObvescenihKrvodajalcev);

        Assert.AreEqual(_novi.Id, (await _db.Termini.AsNoTracking().SingleAsync(t => t.Id == termin.Id)).ZdravnikId);

        var obvestilo = await _db.Obvestila.SingleAsync();
        Assert.AreEqual(ana.UporabnikId, obvestilo.UporabnikId);
        Assert.AreEqual(termin.Id, obvestilo.TerminId);
        Assert.IsFalse(obvestilo.Prebrano);
        StringAssert.Contains(obvestilo.Vsebina, "zamenjan");
        StringAssert.Contains(obvestilo.Vsebina, "Petra Kovač");
    }

    [TestMethod]
    public async Task Test_Zamenjava_VecRezervacij_ObvesceniSamoAktivni()
    {
        var termin = PrihodnjiTermin();
        var ana = DodajKrvodajalca(_db, "ana@krvko.si");
        var bor = DodajKrvodajalca(_db, "bor@krvko.si", ime: "Bor");
        var cene = DodajKrvodajalca(_db, "cene@krvko.si", ime: "Cene");
        Rezervacija(termin, ana);
        Rezervacija(termin, bor);
        Rezervacija(termin, cene, StatusiDarovanja.Preklicano);

        var rezultat = await Zamenjaj(termin.Id, _novi.Id);

        Assert.AreEqual(2, Vsebina(rezultat).ObvescenihKrvodajalcev);
        var prejemniki = await _db.Obvestila.Select(o => o.UporabnikId).ToListAsync();
        CollectionAssert.AreEquivalent(new[] { ana.UporabnikId, bor.UporabnikId }, prejemniki);
    }

    [TestMethod]
    public async Task Test_Zamenjava_TerminBrezRezervacije_BrezObvestila()
    {
        var termin = PrihodnjiTermin();

        var rezultat = await Zamenjaj(termin.Id, _novi.Id);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(0, Vsebina(rezultat).ObvescenihKrvodajalcev);
        Assert.AreEqual(_novi.Id, (await _db.Termini.AsNoTracking().SingleAsync(t => t.Id == termin.Id)).ZdravnikId);
        Assert.AreEqual(0, await _db.Obvestila.CountAsync());
    }

    [TestMethod]
    public async Task Test_Zamenjava_NoviZdravnikVidiTermin()
    {
        var termin = PrihodnjiTermin();
        await Zamenjaj(termin.Id, _novi.Id);

        var zdravnikov = Prijavi(Pripravi(new TerminiController(_db)), _novi.UporabnikId, Vloge.Zdravnik);
        var moji = Vsebina(await zdravnikov.Moji(null));

        Assert.IsTrue(moji.Any(t => t.Id == termin.Id));
    }

    [TestMethod]
    public async Task Test_Zamenjava_NeobstojecTermin_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await Zamenjaj(9999, _novi.Id)));
    }

    [TestMethod]
    public async Task Test_Zamenjava_NeobstojecZdravnik_VrneBadRequest()
    {
        var termin = PrihodnjiTermin();

        Assert.AreEqual(400, Status(await Zamenjaj(termin.Id, 9999)));
    }

    [TestMethod]
    public async Task Test_Zamenjava_NeaktivenZdravnik_VrneBadRequest()
    {
        var termin = PrihodnjiTermin();
        var uporabnik = await _db.Uporabniki.SingleAsync(u => u.Id == _novi.UporabnikId);
        uporabnik.Aktiven = false;
        await _db.SaveChangesAsync();

        Assert.AreEqual(400, Status(await Zamenjaj(termin.Id, _novi.Id)));
    }

    [TestMethod]
    public async Task Test_Zamenjava_IstiZdravnik_VrneConflict()
    {
        var termin = PrihodnjiTermin();

        Assert.AreEqual(409, Status(await Zamenjaj(termin.Id, _stari.Id)));
    }

    [TestMethod]
    public async Task Test_Zamenjava_ZdravnikBrezLokacije_VrneConflictInBrezObvestila()
    {
        var termin = PrihodnjiTermin();
        Rezervacija(termin, DodajKrvodajalca(_db));
        var tretji = DodajZdravnika(_db, "tretji@krvko.si", "LIC-3");

        var rezultat = await Zamenjaj(termin.Id, tretji.Id);

        Assert.AreEqual(409, Status(rezultat));
        Assert.AreEqual(_stari.Id, (await _db.Termini.AsNoTracking().SingleAsync(t => t.Id == termin.Id)).ZdravnikId);
        Assert.AreEqual(0, await _db.Obvestila.CountAsync());
    }

    [TestMethod]
    public async Task Test_Zamenjava_ZdravnikZasedenObIstemCasu_VrneConflict()
    {
        var termin = PrihodnjiTermin();
        DodajTermin(_db, _novi, _lokacija, termin.DatumCasDogodka);

        Assert.AreEqual(409, Status(await Zamenjaj(termin.Id, _novi.Id)));
    }

    [TestMethod]
    public async Task Test_Zamenjava_PotekelTermin_VrneConflict()
    {
        var pretekli = DodajTermin(_db, _stari, _lokacija, DateTime.UtcNow.AddDays(-1));

        Assert.AreEqual(409, Status(await Zamenjaj(pretekli.Id, _novi.Id)));
    }

    [TestMethod]
    public async Task Test_Zamenjava_OdpovedanTermin_VrneConflict()
    {
        var termin = PrihodnjiTermin();
        termin.Odpovedan = true;
        await _db.SaveChangesAsync();

        Assert.AreEqual(409, Status(await Zamenjaj(termin.Id, _novi.Id)));
    }
}
