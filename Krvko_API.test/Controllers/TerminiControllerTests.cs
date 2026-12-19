using System.Security.Claims;
using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Models;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #13 Upravljanje urnikov lokacij
[TestClass]
public class TerminiControllerTests
{
    private KrvkoDbContext _db = null!;
    private TerminiController _controller = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new TerminiController(_db));
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    // ---------- pomožne funkcije ----------

    private static DateTime Cez(int dni, int ura = 8, int minuta = 0)
        => DateTime.UtcNow.Date.AddDays(dni).AddHours(ura).AddMinutes(minuta);

    // Nastavi "prijavljenega" uporabnika (claim iz žetona)
    private void Prijavi(int uporabnikId, string tipClaima = "sub")
    {
        var ctx = _controller.ControllerContext.HttpContext ?? new DefaultHttpContext();
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(tipClaima, uporabnikId.ToString()) }, "test"));
        _controller.ControllerContext.HttpContext = ctx;
    }

    // Zdravnik z dovoljenjem za lokacijo, že prijavljen
    private (Zdravnik zdravnik, LokacijaDarovanja lokacija) PrijavljenZdravnikSLokacijo()
    {
        var z = DodajZdravnika(_db);
        var l = DodajLokacijo(_db);
        _db.ZdravnikLokacije.Add(new ZdravnikLokacija { ZdravnikId = z.Id, LokacijaDarovanjaId = l.Id });
        _db.SaveChanges();
        Prijavi(z.UporabnikId);
        return (z, l);
    }

    private Termin NovTermin(Zdravnik z, LokacijaDarovanja l, DateTime cas, int prostaMesta = 5)
    {
        var termin = new Termin { ZdravnikId = z.Id, LokacijaDarovanjaId = l.Id, DatumCasDogodka = cas, ProstaMesta = prostaMesta };
        _db.Termini.Add(termin);
        _db.SaveChanges();
        return termin;
    }

    private static UrnikUstvariDto Urnik(int lokacijaId, DateTime od, DateTime konec, int trajanje = 30, int mesta = 5)
        => new(lokacijaId, od, konec, trajanje, mesta);

    // ---------- Prepoznava zdravnika iz žetona ----------

    [TestMethod]
    public async Task Test_Moji_BrezPrijave_VrneForbidden()
    {
        Assert.AreEqual(403, Status(await _controller.Moji(null)));
    }

    [TestMethod]
    public async Task Test_Moji_ClaimNiStevilo_VrneForbidden()
    {
        var ctx = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", "ni-stevilo") }, "test"))
        };
        _controller.ControllerContext.HttpContext = ctx;

        Assert.AreEqual(403, Status(await _controller.Moji(null)));
    }

    [TestMethod]
    public async Task Test_Moji_UporabnikNiZdravnik_VrneForbidden()
    {
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");
        Prijavi(k.UporabnikId);

        Assert.AreEqual(403, Status(await _controller.Moji(null)));
    }

    [TestMethod]
    public async Task Test_Moji_IdVClaimuNameIdentifier_PrepozaZdravnika()
    {
        var z = DodajZdravnika(_db);
        Prijavi(z.UporabnikId, ClaimTypes.NameIdentifier);

        Assert.AreEqual(200, Status(await _controller.Moji(null)));
    }

    // ---------- Moji termini ----------

    [TestMethod]
    public async Task Test_Moji_VrneSamoLastneTermineRazvrscenePoCasu()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        var drug = DodajZdravnika(_db, "drug@krvko.si", "LIC-2");
        NovTermin(z, l, Cez(20));
        NovTermin(z, l, Cez(10));
        NovTermin(drug, l, Cez(15));

        var rezultat = await _controller.Moji(null);

        Assert.AreEqual(200, Status(rezultat));
        var seznam = Vsebina(rezultat);
        Assert.AreEqual(2, seznam.Count);
        Assert.IsTrue(seznam[0].DatumCasDogodka < seznam[1].DatumCasDogodka);
    }

    [TestMethod]
    public async Task Test_Moji_FilterPoLokaciji_VrneSamoTermineNaTejLokaciji()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        var druga = DodajLokacijo(_db, "Druga", "TestMestoB");
        NovTermin(z, l, Cez(10));
        NovTermin(z, druga, Cez(11));

        var seznam = Vsebina(await _controller.Moji(druga.Id));

        Assert.AreEqual(1, seznam.Count);
        Assert.AreEqual(druga.Id, seznam[0].LokacijaDarovanjaId);
    }

    // ---------- #13 Dodajanje novega urnika ----------

    [TestMethod]
    public async Task Test_DodajUrnik_VeljavenUrnik_VrneCreatedInUstvariTermine()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();

        // 8:00–10:00 po 30 minut → 8:00, 8:30, 9:00, 9:30
        var rezultat = await _controller.DodajUrnik(Urnik(l.Id, Cez(30), Cez(30, 10)));

        Assert.AreEqual(201, Status(rezultat));
        var termini = Vsebina(rezultat);
        Assert.AreEqual(4, termini.Count);
        Assert.AreEqual(Cez(30, 8), termini[0].DatumCasDogodka);
        Assert.AreEqual(Cez(30, 9, 30), termini[3].DatumCasDogodka);
        Assert.IsTrue(termini.All(t => t.ProstaMesta == 5 && t.ZdravnikId == z.Id && t.LokacijaDarovanjaId == l.Id));
        Assert.AreEqual(4, await _db.Termini.CountAsync());
    }

    [TestMethod]
    public async Task Test_DodajUrnik_NepopolnTerminNaKoncu_SeNeUstvari()
    {
        var (_, l) = PrijavljenZdravnikSLokacijo();

        // 8:00–9:45 po 30 minut → 3 cela termina (8:00, 8:30, 9:00), ostanek 45 min ne gre
        var termini = Vsebina(await _controller.DodajUrnik(Urnik(l.Id, Cez(30), Cez(30, 9, 45))));

        Assert.AreEqual(3, termini.Count);
    }

    [TestMethod]
    public async Task Test_DodajUrnik_NaslednjiUrnikTakoj_NiPrekrivanja()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        NovTermin(z, l, Cez(30, 10));   // obstoječ termin ob 10:00 = konec novega urnika

        var rezultat = await _controller.DodajUrnik(Urnik(l.Id, Cez(30), Cez(30, 10)));

        Assert.AreEqual(201, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_DodajUrnik_PrekrivajocUrnik_VrneConflict()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        NovTermin(z, l, Cez(30, 9));

        var rezultat = await _controller.DodajUrnik(Urnik(l.Id, Cez(30), Cez(30, 10)));

        Assert.AreEqual(409, Status(rezultat));
        Assert.AreEqual(1, await _db.Termini.CountAsync());   // novi termini niso bili dodani
    }

    [TestMethod]
    public async Task Test_DodajUrnik_TujaLokacija_VrneForbidden()
    {
        PrijavljenZdravnikSLokacijo();
        var tuja = DodajLokacijo(_db, "Tuja", "TestMestoB");   // zdravniku ni dodeljena

        var rezultat = await _controller.DodajUrnik(Urnik(tuja.Id, Cez(30), Cez(30, 10)));

        Assert.AreEqual(403, Status(rezultat));
        Assert.AreEqual(0, await _db.Termini.CountAsync());
    }

    [TestMethod]
    public async Task Test_DodajUrnik_NeaktivnaLokacija_VrneBadRequest()
    {
        var (_, l) = PrijavljenZdravnikSLokacijo();
        l.Aktivna = false;
        _db.SaveChanges();

        Assert.AreEqual(400, Status(await _controller.DodajUrnik(Urnik(l.Id, Cez(30), Cez(30, 10)))));
    }

    [TestMethod]
    public async Task Test_DodajUrnik_NeobstojecaLokacija_VrneBadRequest()
    {
        var z = DodajZdravnika(_db);
        _db.ZdravnikLokacije.Add(new ZdravnikLokacija { ZdravnikId = z.Id, LokacijaDarovanjaId = 999 });
        _db.SaveChanges();
        Prijavi(z.UporabnikId);

        Assert.AreEqual(400, Status(await _controller.DodajUrnik(Urnik(999, Cez(30), Cez(30, 10)))));
    }

    [TestMethod]
    public async Task Test_DodajUrnik_ZacetekPoKoncu_VrneBadRequest()
    {
        var (_, l) = PrijavljenZdravnikSLokacijo();

        Assert.AreEqual(400, Status(await _controller.DodajUrnik(Urnik(l.Id, Cez(30, 10), Cez(30, 8)))));
    }

    [TestMethod]
    public async Task Test_DodajUrnik_UrnikVPreteklosti_VrneBadRequest()
    {
        var (_, l) = PrijavljenZdravnikSLokacijo();
        var od = DateTime.UtcNow.AddDays(-1);

        Assert.AreEqual(400, Status(await _controller.DodajUrnik(Urnik(l.Id, od, od.AddHours(2)))));
    }

    [TestMethod]
    public async Task Test_DodajUrnik_PrekratkoObdobje_VrneBadRequest()
    {
        var (_, l) = PrijavljenZdravnikSLokacijo();

        // 20 minut, termin traja 30 → noben termin ne gre v obdobje
        Assert.AreEqual(400, Status(await _controller.DodajUrnik(Urnik(l.Id, Cez(30), Cez(30, 8, 20)))));
    }

    [TestMethod]
    public async Task Test_DodajUrnik_PrevecTerminov_VrneBadRequest()
    {
        var (_, l) = PrijavljenZdravnikSLokacijo();

        // 30 ur po 30 minut = 60 terminov (največ 50)
        var rezultat = await _controller.DodajUrnik(Urnik(l.Id, Cez(30, 0), Cez(31, 6)));

        Assert.AreEqual(400, Status(rezultat));
        Assert.AreEqual(0, await _db.Termini.CountAsync());
    }

    [TestMethod]
    public async Task Test_DodajUrnik_UporabnikNiZdravnik_VrneForbidden()
    {
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");
        Prijavi(k.UporabnikId);
        var l = DodajLokacijo(_db);

        Assert.AreEqual(403, Status(await _controller.DodajUrnik(Urnik(l.Id, Cez(30), Cez(30, 10)))));
    }

    // ---------- #13 Sprememba obstoječega termina ----------

    [TestMethod]
    public async Task Test_Uredi_SpremembaCasaInMest_VrneNoContentInShrani()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        var t = NovTermin(z, l, Cez(30));

        var rezultat = await _controller.Uredi(t.Id, new TerminUrediDto(Cez(30, 12), 3));

        Assert.AreEqual(204, Status(rezultat));
        var shranjen = await _db.Termini.FindAsync(t.Id);
        Assert.AreEqual(Cez(30, 12), shranjen!.DatumCasDogodka);
        Assert.AreEqual(3, shranjen.ProstaMesta);
    }

    [TestMethod]
    public async Task Test_Uredi_SpremembaCasa_ObvestiKrvodajalceZRezervacijo()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        var t = NovTermin(z, l, Cez(30));
        var rezerviran = DodajKrvodajalca(_db, email: "ana@krvko.si");
        var preklican = DodajKrvodajalca(_db, email: "bor@krvko.si", ime: "Bor");
        _db.Darovanja.Add(new Darovanje { KrvodajalecId = rezerviran.Id, TerminId = t.Id, Status = StatusiDarovanja.Rezervirano });
        _db.Darovanja.Add(new Darovanje { KrvodajalecId = preklican.Id, TerminId = t.Id, Status = StatusiDarovanja.Preklicano });
        _db.SaveChanges();

        await _controller.Uredi(t.Id, new TerminUrediDto(Cez(30, 12), 5));

        var obvestila = await _db.Obvestila.ToListAsync();
        Assert.AreEqual(1, obvestila.Count);                       // samo za aktivno rezervacijo
        Assert.AreEqual(rezerviran.UporabnikId, obvestila[0].UporabnikId);
        Assert.AreEqual(t.Id, obvestila[0].TerminId);
        Assert.IsFalse(obvestila[0].Prebrano);
        StringAssert.Contains(obvestila[0].Vsebina, "prestavljen");
    }

    [TestMethod]
    public async Task Test_Uredi_SamoSteviloMest_NeObvestiNikogarInDelujeTudiZaPreteklTermin()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        var cas = Cez(-5);   // termin je v preteklosti, čas pa se ne spreminja
        var t = NovTermin(z, l, cas);
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");
        _db.Darovanja.Add(new Darovanje { KrvodajalecId = k.Id, TerminId = t.Id, Status = StatusiDarovanja.Rezervirano });
        _db.SaveChanges();

        var rezultat = await _controller.Uredi(t.Id, new TerminUrediDto(cas, 2));

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual(2, (await _db.Termini.FindAsync(t.Id))!.ProstaMesta);
        Assert.AreEqual(0, await _db.Obvestila.CountAsync());
    }

    [TestMethod]
    public async Task Test_Uredi_NaCasVPreteklosti_VrneBadRequest()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        var t = NovTermin(z, l, Cez(30));

        Assert.AreEqual(400, Status(await _controller.Uredi(t.Id, new TerminUrediDto(Cez(-1), 5))));
        Assert.AreEqual(Cez(30), (await _db.Termini.FindAsync(t.Id))!.DatumCasDogodka);   // ni spremenjeno
    }

    [TestMethod]
    public async Task Test_Uredi_NaCasDrugegaTermina_VrneConflict()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        var t = NovTermin(z, l, Cez(30, 8));
        NovTermin(z, l, Cez(30, 9));

        Assert.AreEqual(409, Status(await _controller.Uredi(t.Id, new TerminUrediDto(Cez(30, 9), 5))));
    }

    [TestMethod]
    public async Task Test_Uredi_NeobstojecTermin_VrneNotFound()
    {
        PrijavljenZdravnikSLokacijo();

        Assert.AreEqual(404, Status(await _controller.Uredi(999, new TerminUrediDto(Cez(30), 5))));
    }

    [TestMethod]
    public async Task Test_Uredi_TerminDrugegaZdravnika_VrneForbidden()
    {
        var (_, l) = PrijavljenZdravnikSLokacijo();
        var drug = DodajZdravnika(_db, "drug@krvko.si", "LIC-2");
        var t = NovTermin(drug, l, Cez(30));

        Assert.AreEqual(403, Status(await _controller.Uredi(t.Id, new TerminUrediDto(Cez(30, 12), 5))));
    }

    [TestMethod]
    public async Task Test_Uredi_LokacijaVecNiDovoljena_VrneForbidden()
    {
        var (z, _) = PrijavljenZdravnikSLokacijo();
        var tuja = DodajLokacijo(_db, "Tuja", "TestMestoB");
        var t = NovTermin(z, tuja, Cez(30));   // zdravnik nima dovoljenja za to lokacijo

        Assert.AreEqual(403, Status(await _controller.Uredi(t.Id, new TerminUrediDto(Cez(30, 12), 5))));
    }

    [TestMethod]
    public async Task Test_Uredi_UporabnikNiZdravnik_VrneForbidden()
    {
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");
        Prijavi(k.UporabnikId);

        Assert.AreEqual(403, Status(await _controller.Uredi(1, new TerminUrediDto(Cez(30), 5))));
    }

    // ---------- Brisanje termina ----------

    [TestMethod]
    public async Task Test_Izbrisi_LastenTerminBrezDarovanj_VrneNoContent()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        var t = NovTermin(z, l, Cez(30));

        var rezultat = await _controller.Izbrisi(t.Id);

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual(0, await _db.Termini.CountAsync());
    }

    [TestMethod]
    public async Task Test_Izbrisi_TerminZDarovanji_VrneConflict()
    {
        var (z, l) = PrijavljenZdravnikSLokacijo();
        var t = NovTermin(z, l, Cez(30));
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");
        _db.Darovanja.Add(new Darovanje { KrvodajalecId = k.Id, TerminId = t.Id, Status = StatusiDarovanja.Rezervirano });
        _db.SaveChanges();

        Assert.AreEqual(409, Status(await _controller.Izbrisi(t.Id)));
        Assert.AreEqual(1, await _db.Termini.CountAsync());
    }

    [TestMethod]
    public async Task Test_Izbrisi_NeobstojecTermin_VrneNotFound()
    {
        PrijavljenZdravnikSLokacijo();

        Assert.AreEqual(404, Status(await _controller.Izbrisi(999)));
    }

    [TestMethod]
    public async Task Test_Izbrisi_TerminDrugegaZdravnika_VrneForbidden()
    {
        var (_, l) = PrijavljenZdravnikSLokacijo();
        var drug = DodajZdravnika(_db, "drug@krvko.si", "LIC-2");
        var t = NovTermin(drug, l, Cez(30));

        Assert.AreEqual(403, Status(await _controller.Izbrisi(t.Id)));
        Assert.AreEqual(1, await _db.Termini.CountAsync());
    }

    [TestMethod]
    public async Task Test_Izbrisi_LokacijaVecNiDovoljena_VrneForbidden()
    {
        var (z, _) = PrijavljenZdravnikSLokacijo();
        var tuja = DodajLokacijo(_db, "Tuja", "TestMestoB");
        var t = NovTermin(z, tuja, Cez(30));

        Assert.AreEqual(403, Status(await _controller.Izbrisi(t.Id)));
    }

    [TestMethod]
    public async Task Test_Izbrisi_UporabnikNiZdravnik_VrneForbidden()
    {
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");
        Prijavi(k.UporabnikId);

        Assert.AreEqual(403, Status(await _controller.Izbrisi(1)));
    }
}