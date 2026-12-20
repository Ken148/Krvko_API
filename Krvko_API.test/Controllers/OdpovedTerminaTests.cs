using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.EntityFrameworkCore;
using Models;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

[TestClass]
public class OdpovedTerminaTests
{
    private KrvkoDbContext _db = null!;
    private TerminiController _controller = null!;
    private Zdravnik _zdravnik = null!;
    private LokacijaDarovanja _lokacija = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new TerminiController(_db));
        _zdravnik = DodajZdravnika(_db);
        _lokacija = DodajLokacijo(_db);
        _db.ZdravnikLokacije.Add(new ZdravnikLokacija { ZdravnikId = _zdravnik.Id, LokacijaDarovanjaId = _lokacija.Id });
        _db.SaveChanges();
        Prijavi(_controller, _zdravnik.UporabnikId, Vloge.Zdravnik);
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    private Termin PrihodnjiTermin(Zdravnik? z = null, int prostaMesta = 5)
        => DodajTermin(_db, z ?? _zdravnik, _lokacija, DateTime.UtcNow.Date.AddDays(3).AddHours(9), prostaMesta);

    private Darovanje Rezervacija(Termin t, Krvodajalec k, string status = StatusiDarovanja.Rezervirano)
    {
        var d = new Darovanje { KrvodajalecId = k.Id, TerminId = t.Id, Status = status };
        _db.Darovanja.Add(d);
        _db.SaveChanges();
        return d;
    }


    [TestMethod]
    public async Task Test_Odpoved_BrezRezervacij_VrneOkInOznaciTermin()
    {
        var termin = PrihodnjiTermin();

        var rezultat = await _controller.Odpovej(termin.Id);

        Assert.AreEqual(200, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual(termin.Id, dto.TerminId);
        Assert.AreEqual(0, dto.PreklicaneRezervacije);

        var izBaze = await _db.Termini.AsNoTracking().SingleAsync(t => t.Id == termin.Id);
        Assert.IsTrue(izBaze.Odpovedan);
        Assert.AreEqual(0, izBaze.ProstaMesta);
        Assert.AreEqual(0, await _db.Obvestila.CountAsync());
    }

    [TestMethod]
    public async Task Test_Odpoved_TerminNiVecMedProstimi()
    {
        var termin = PrihodnjiTermin();
        await _controller.Odpovej(termin.Id);

        var lokacije = new LokacijeController(_db);
        var prosti = Vsebina(await lokacije.ProstiTermini(_lokacija.Id, null, null));
        Assert.IsFalse(prosti.Any(t => t.Id == termin.Id));
    }


    [TestMethod]
    public async Task Test_Odpoved_ZRezervacijami_RezervacijePreklicaneInObvestila()
    {
        var termin = PrihodnjiTermin(prostaMesta: 3);
        var ana = DodajKrvodajalca(_db, "ana@krvko.si");
        var bor = DodajKrvodajalca(_db, "bor@krvko.si", ime: "Bor");
        var cene = DodajKrvodajalca(_db, "cene@krvko.si", ime: "Cene");
        var r1 = Rezervacija(termin, ana);
        var r2 = Rezervacija(termin, bor);
        var odjavljena = Rezervacija(termin, cene, StatusiDarovanja.Preklicano);

        var rezultat = await _controller.Odpovej(termin.Id);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(2, Vsebina(rezultat).PreklicaneRezervacije);

        var statusi = await _db.Darovanja.AsNoTracking()
            .Where(d => d.TerminId == termin.Id).ToDictionaryAsync(d => d.Id, d => d.Status);
        Assert.AreEqual(StatusiDarovanja.Preklicano, statusi[r1.Id]);
        Assert.AreEqual(StatusiDarovanja.Preklicano, statusi[r2.Id]);
        Assert.AreEqual(StatusiDarovanja.Preklicano, statusi[odjavljena.Id]);

        var prejemniki = await _db.Obvestila.Select(o => o.UporabnikId).ToListAsync();
        CollectionAssert.AreEquivalent(new[] { ana.UporabnikId, bor.UporabnikId }, prejemniki);
        Assert.IsTrue(await _db.Obvestila.AllAsync(o => o.TerminId == termin.Id && !o.Prebrano
            && o.Vsebina.Contains("odpovedan")));
    }

    [TestMethod]
    public async Task Test_Odpoved_OpravljenoDarovanjeOstaneNespremenjeno()
    {
        var termin = PrihodnjiTermin();
        var opravljeno = Rezervacija(termin, DodajKrvodajalca(_db), StatusiDarovanja.Opravljeno);

        var rezultat = await _controller.Odpovej(termin.Id);

        Assert.AreEqual(0, Vsebina(rezultat).PreklicaneRezervacije);
        var izBaze = await _db.Darovanja.AsNoTracking().SingleAsync(d => d.Id == opravljeno.Id);
        Assert.AreEqual(StatusiDarovanja.Opravljeno, izBaze.Status);
    }

    [TestMethod]
    public async Task Test_Odpoved_NaOdpovedanTerminSeNeDaNarociti()
    {
        var termin = PrihodnjiTermin();
        await _controller.Odpovej(termin.Id);

        var krvodajalec = DodajKrvodajalca(_db);
        var kc = Prijavi(Pripravi(new TerminiController(_db)), krvodajalec.UporabnikId, Vloge.Krvodajalec);

        Assert.AreEqual(409, Status(await kc.Rezerviraj(termin.Id)));
    }

    [TestMethod]
    public async Task Test_Odpoved_OdpovedanegaTerminaNiMogoceUrejati()
    {
        var termin = PrihodnjiTermin();
        await _controller.Odpovej(termin.Id);

        var rezultat = await _controller.Uredi(termin.Id, new TerminUrediDto(termin.DatumCasDogodka.AddHours(1), 4));

        Assert.AreEqual(409, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_Odpoved_MojiTerminiPokazejoOdpoved()
    {
        var termin = PrihodnjiTermin();
        await _controller.Odpovej(termin.Id);

        var moji = Vsebina(await _controller.Moji(null));

        Assert.IsTrue(moji.Single(t => t.Id == termin.Id).Odpovedan);
    }


    [TestMethod]
    public async Task Test_Odpoved_TujTermin_VrneForbiddenInNicNeSpremeni()
    {
        var drugi = DodajZdravnika(_db, "drugi@krvko.si", "LIC-2");
        var tuj = PrihodnjiTermin(drugi);
        var rez = Rezervacija(tuj, DodajKrvodajalca(_db));

        var rezultat = await _controller.Odpovej(tuj.Id);

        Assert.AreEqual(403, Status(rezultat));
        Assert.IsFalse((await _db.Termini.AsNoTracking().SingleAsync(t => t.Id == tuj.Id)).Odpovedan);
        Assert.AreEqual(StatusiDarovanja.Rezervirano,
            (await _db.Darovanja.AsNoTracking().SingleAsync(d => d.Id == rez.Id)).Status);
        Assert.AreEqual(0, await _db.Obvestila.CountAsync());
    }


    [TestMethod]
    public async Task Test_Odpoved_NeobstojecTermin_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.Odpovej(9999)));
    }

    [TestMethod]
    public async Task Test_Odpoved_ZeOdpovedan_VrneConflict()
    {
        var termin = PrihodnjiTermin();
        await _controller.Odpovej(termin.Id);

        Assert.AreEqual(409, Status(await _controller.Odpovej(termin.Id)));
    }

    [TestMethod]
    public async Task Test_Odpoved_PotekelTermin_VrneConflict()
    {
        var pretekli = DodajTermin(_db, _zdravnik, _lokacija, DateTime.UtcNow.AddDays(-1));

        Assert.AreEqual(409, Status(await _controller.Odpovej(pretekli.Id)));
    }

    [TestMethod]
    public async Task Test_Odpoved_UporabnikNiZdravnik_VrneForbidden()
    {
        var krvodajalec = DodajKrvodajalca(_db);
        var c = Prijavi(Pripravi(new TerminiController(_db)), krvodajalec.UporabnikId, Vloge.Krvodajalec);

        Assert.AreEqual(403, Status(await c.Odpovej(PrihodnjiTermin().Id)));
    }

    [TestMethod]
    public async Task Test_Odpoved_OdpovedanTerminNeBlokiraNovegaUrnika()
    {
        var termin = PrihodnjiTermin();
        await _controller.Odpovej(termin.Id);

        var rezultat = await _controller.DodajUrnik(new UrnikUstvariDto(
            _lokacija.Id, termin.DatumCasDogodka, termin.DatumCasDogodka.AddMinutes(30), 30, 5));

        Assert.AreEqual(201, Status(rezultat));
    }
}
