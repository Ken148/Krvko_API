using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Microsoft.EntityFrameworkCore;
using Models;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #11 (status lokacije), #12 Filtriranje po mestu/regiji in #14 Pregled prostih terminov
[TestClass]
public class LokacijeFiltriTerminiTests
{
    private KrvkoDbContext _db = null!;
    private LokacijeController _controller = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new LokacijeController(_db));
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    // ---------- pomožne funkcije ----------

    // Čas čez 'dni' dni ob določeni uri (vedno v prihodnosti)
    private static DateTime Cez(int dni, int ura = 8) => DateTime.UtcNow.Date.AddDays(dni).AddHours(ura);

    private static DateOnly Datum(int dni) => DateOnly.FromDateTime(DateTime.UtcNow.AddDays(dni));

    private Termin NovTermin(Zdravnik z, LokacijaDarovanja l, DateTime cas, int prostaMesta = 5)
    {
        var termin = new Termin
        {
            ZdravnikId = z.Id,
            LokacijaDarovanjaId = l.Id,
            DatumCasDogodka = cas,
            ProstaMesta = prostaMesta
        };
        _db.Termini.Add(termin);
        _db.SaveChanges();
        return termin;
    }

    private LokacijaDarovanja NeaktivnaLokacija(string naziv, string mesto, string regija)
    {
        var l = DodajLokacijo(_db, naziv, mesto, regija);
        l.Aktivna = false;
        _db.SaveChanges();
        return l;
    }

    // ---------- #11 Neaktivne lokacije v iskanju ----------

    [TestMethod]
    public async Task Test_Isci_NeaktivnaLokacija_SeNePrikaze()
    {
        DodajLokacijo(_db, "Aktivna lokacija", "TestMestoAkt", "TestRegijaAkt");
        NeaktivnaLokacija("Neaktivna lokacija", "TestMestoNeakt", "TestRegijaNeakt");

        var vse = Vsebina(await _controller.Isci(null, null, null));

        Assert.IsTrue(vse.Any(l => l.Naziv == "Aktivna lokacija"));
        Assert.IsFalse(vse.Any(l => l.Naziv == "Neaktivna lokacija"));
    }

    // ---------- #12 Filtriranje po mestu/regiji ----------

    [TestMethod]
    public async Task Test_Isci_FilterPoMestu_VrneSamoLokacijeVTemMestu()
    {
        DodajLokacijo(_db, "A", "TestMestoA", "TestRegija1");
        DodajLokacijo(_db, "B", "TestMestoB", "TestRegija1");

        var seznam = Vsebina(await _controller.Isci(null, "TestMestoA", null));

        Assert.AreEqual(1, seznam.Count);
        Assert.AreEqual("A", seznam[0].Naziv);
    }

    [TestMethod]
    public async Task Test_Isci_FilterPoRegiji_VrneSamoLokacijeVTejRegiji()
    {
        DodajLokacijo(_db, "A", "TestMestoA", "TestRegija1");
        DodajLokacijo(_db, "B", "TestMestoB", "TestRegija1");
        DodajLokacijo(_db, "C", "TestMestoC", "TestRegija2");

        var seznam = Vsebina(await _controller.Isci(null, null, "TestRegija1"));

        Assert.AreEqual(2, seznam.Count);
        Assert.IsTrue(seznam.All(l => l.Regija == "TestRegija1"));
    }

    [TestMethod]
    public async Task Test_Isci_KombinacijaMestaInRegije_VrneSamoUstrezno()
    {
        DodajLokacijo(_db, "A", "TestMestoA", "TestRegija1");
        DodajLokacijo(_db, "B", "TestMestoB", "TestRegija1");

        var seznam = Vsebina(await _controller.Isci(null, "TestMestoB", "TestRegija1"));

        Assert.AreEqual(1, seznam.Count);
        Assert.AreEqual("B", seznam[0].Naziv);
    }

    [TestMethod]
    public async Task Test_Isci_KombinacijaMestaInNapacneRegije_VrnePrazenSeznam()
    {
        DodajLokacijo(_db, "A", "TestMestoA", "TestRegija1");

        var rezultat = await _controller.Isci(null, "TestMestoA", "TestRegijaNapacna");

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(0, Vsebina(rezultat).Count);
    }

    [TestMethod]
    public async Task Test_Isci_MestoBrezLokacij_VrnePrazenSeznam()
    {
        DodajLokacijo(_db, "A", "TestMestoA", "TestRegija1");

        var rezultat = await _controller.Isci(null, "MestoBrezLokacij", null);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(0, Vsebina(rezultat).Count);
    }

    [TestMethod]
    public async Task Test_Mesta_VrneRazlicnaMestaAktivnihLokacijRazvrscena()
    {
        DodajLokacijo(_db, "A1", "TestMestoB", "TestRegija1");
        DodajLokacijo(_db, "A2", "TestMestoB", "TestRegija1");   // podvojeno mesto
        DodajLokacijo(_db, "B", "TestMestoA", "TestRegija1");
        NeaktivnaLokacija("C", "TestMestoNeaktivno", "TestRegija1");

        var rezultat = await _controller.Mesta();

        Assert.AreEqual(200, Status(rezultat));
        var mesta = Vsebina(rezultat);
        Assert.AreEqual(1, mesta.Count(m => m == "TestMestoB"));            // vsako mesto enkrat
        Assert.IsFalse(mesta.Contains("TestMestoNeaktivno"));               // neaktivne ni
        Assert.IsTrue(mesta.IndexOf("TestMestoA") < mesta.IndexOf("TestMestoB"));   // abecedni vrstni red
    }

    [TestMethod]
    public async Task Test_Regije_VrneRazlicneRegijeBrezPraznihInNeaktivnih()
    {
        DodajLokacijo(_db, "A1", "TestMestoA", "TestRegijaB");
        DodajLokacijo(_db, "A2", "TestMestoB", "TestRegijaB");   // podvojena regija
        DodajLokacijo(_db, "B", "TestMestoC", "TestRegijaA");
        var brezRegije = DodajLokacijo(_db, "C", "TestMestoD", "x");
        brezRegije.Regija = null;
        _db.SaveChanges();
        NeaktivnaLokacija("D", "TestMestoE", "TestRegijaNeaktivna");

        var rezultat = await _controller.Regije();

        Assert.AreEqual(200, Status(rezultat));
        var regije = Vsebina(rezultat);
        Assert.AreEqual(1, regije.Count(r => r == "TestRegijaB"));
        Assert.IsFalse(regije.Contains("TestRegijaNeaktivna"));
        Assert.IsFalse(regije.Contains(null!));
        Assert.IsTrue(regije.IndexOf("TestRegijaA") < regije.IndexOf("TestRegijaB"));
    }

    // ---------- #14 Pregled prostih terminov ----------

    [TestMethod]
    public async Task Test_ProstiTermini_LokacijaSProstimiTermini_VrneSamoPrihodnjeProsteRazvrscene()
    {
        var l = DodajLokacijo(_db);
        var z = DodajZdravnika(_db);
        NovTermin(z, l, Cez(20));                          // ✔
        NovTermin(z, l, Cez(10));                          // ✔ (prej)
        NovTermin(z, l, Cez(-5));                          // ✘ pretekel
        NovTermin(z, l, Cez(15), prostaMesta: 0);          // ✘ poln

        var rezultat = await _controller.ProstiTermini(l.Id, null, null);

        Assert.AreEqual(200, Status(rezultat));
        var termini = Vsebina(rezultat);
        Assert.AreEqual(2, termini.Count);
        Assert.IsTrue(termini[0].DatumCas < termini[1].DatumCas);   // razvrščeni po času
        Assert.AreEqual("Marko Zupan", termini[0].Zdravnik);
    }

    [TestMethod]
    public async Task Test_ProstiTermini_TerminiNaDrugiLokaciji_SeNeVrnejo()
    {
        var a = DodajLokacijo(_db, "A", "TestMestoA");
        var b = DodajLokacijo(_db, "B", "TestMestoB");
        NovTermin(DodajZdravnika(_db), b, Cez(10));

        var termini = Vsebina(await _controller.ProstiTermini(a.Id, null, null));

        Assert.AreEqual(0, termini.Count);
    }

    [TestMethod]
    public async Task Test_ProstiTermini_LokacijaBrezTerminov_VrnePrazenSeznam()
    {
        var l = DodajLokacijo(_db);

        var rezultat = await _controller.ProstiTermini(l.Id, null, null);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(0, Vsebina(rezultat).Count);
    }

    [TestMethod]
    public async Task Test_ProstiTermini_ObdobjeVPreteklosti_NeVrneNicesar()
    {
        var l = DodajLokacijo(_db);
        NovTermin(DodajZdravnika(_db), l, Cez(10));

        var rezultat = await _controller.ProstiTermini(l.Id, Datum(-60), Datum(-30));

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(0, Vsebina(rezultat).Count);
    }

    [TestMethod]
    public async Task Test_ProstiTermini_SamoOd_VrneTerminePoTemDatumu()
    {
        var l = DodajLokacijo(_db);
        var z = DodajZdravnika(_db);
        NovTermin(z, l, Cez(10));
        var pozen = NovTermin(z, l, Cez(20));

        var termini = Vsebina(await _controller.ProstiTermini(l.Id, Datum(15), null));

        Assert.AreEqual(1, termini.Count);
        Assert.AreEqual(pozen.Id, termini[0].Id);
    }

    [TestMethod]
    public async Task Test_ProstiTermini_SamoDo_VrneTerminePredTemDatumom()
    {
        var l = DodajLokacijo(_db);
        var z = DodajZdravnika(_db);
        var zgoden = NovTermin(z, l, Cez(10));
        NovTermin(z, l, Cez(20));

        var termini = Vsebina(await _controller.ProstiTermini(l.Id, null, Datum(15)));

        Assert.AreEqual(1, termini.Count);
        Assert.AreEqual(zgoden.Id, termini[0].Id);
    }

    [TestMethod]
    public async Task Test_ProstiTermini_ObdobjeOdDo_ZadnjiDanJeVkljucen()
    {
        var l = DodajLokacijo(_db);
        var z = DodajZdravnika(_db);
        NovTermin(z, l, Cez(9, 8));
        var vObdobju = NovTermin(z, l, Cez(10, 18));   // zadnji dan obdobja, zvečer – še vključen
        NovTermin(z, l, Cez(11, 8));

        var termini = Vsebina(await _controller.ProstiTermini(l.Id, Datum(10), Datum(10)));

        Assert.AreEqual(1, termini.Count);
        Assert.AreEqual(vObdobju.Id, termini[0].Id);
    }

    [TestMethod]
    public async Task Test_ProstiTermini_ZacetekPoKoncu_VrneBadRequest()
    {
        var l = DodajLokacijo(_db);

        Assert.AreEqual(400, Status(await _controller.ProstiTermini(l.Id, Datum(20), Datum(10))));
    }

    [TestMethod]
    public async Task Test_ProstiTermini_NeaktivnaLokacija_VrnePrazenSeznam()
    {
        var l = NeaktivnaLokacija("Neaktivna", "TestMestoNeakt", "TestRegija1");
        NovTermin(DodajZdravnika(_db), l, Cez(10));

        var rezultat = await _controller.ProstiTermini(l.Id, null, null);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(0, Vsebina(rezultat).Count);
    }

    [TestMethod]
    public async Task Test_ProstiTermini_NeobstojecaLokacija_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.ProstiTermini(999, null, null)));
    }

    // ---------- #11 Aktivacija / deaktivacija lokacije ----------

    [TestMethod]
    public async Task Test_SpremeniStatus_Deaktivacija_VrneNoContentInDeaktivira()
    {
        var l = DodajLokacijo(_db);

        var rezultat = await _controller.SpremeniStatus(l.Id, new LokacijaStatusDto(false));

        Assert.AreEqual(204, Status(rezultat));
        Assert.IsFalse((await _db.Lokacije.FindAsync(l.Id))!.Aktivna);
    }

    [TestMethod]
    public async Task Test_SpremeniStatus_PonovnaAktivacija_VrneNoContentInAktivira()
    {
        var l = NeaktivnaLokacija("Neaktivna", "TestMestoNeakt", "TestRegija1");

        var rezultat = await _controller.SpremeniStatus(l.Id, new LokacijaStatusDto(true));

        Assert.AreEqual(204, Status(rezultat));
        Assert.IsTrue((await _db.Lokacije.FindAsync(l.Id))!.Aktivna);
    }

    [TestMethod]
    public async Task Test_SpremeniStatus_NeobstojecaLokacija_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.SpremeniStatus(999, new LokacijaStatusDto(true))));
    }

    // ---------- #13 Brisanje lokacije, dodeljene zdravnikom ----------

    [TestMethod]
    public async Task Test_Izbrisi_LokacijaDodeljenaZdravniku_VrneConflict()
    {
        var l = DodajLokacijo(_db);
        var z = DodajZdravnika(_db);
        _db.ZdravnikLokacije.Add(new ZdravnikLokacija { ZdravnikId = z.Id, LokacijaDarovanjaId = l.Id });
        _db.SaveChanges();

        var rezultat = await _controller.Izbrisi(l.Id);

        Assert.AreEqual(409, Status(rezultat));
        Assert.IsNotNull(await _db.Lokacije.FindAsync(l.Id));   // lokacija je ostala
    }
}