using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Microsoft.EntityFrameworkCore;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #9 Iskanje lokacij in #10 Prikaz podrobnosti lokacije
[TestClass]
public class LokacijeControllerTests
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

    private static LokacijaUstvariDto NovaLokacija(string prostor = " Dvorana A ")
        => new(" Testna lokacija ", " Glavni trg 1 ", " Kranj ", " Gorenjska ", prostor);

    // ---------- #9 Iskanje ----------

    [TestMethod]
    public async Task Test_Isci_BrezFiltrov_VrneVseRazvrscenePoMestu()
    {
        DodajLokacijo(_db, "UKC Maribor", "Maribor", "Podravska");
        DodajLokacijo(_db, "SB Celje", "Celje", "Savinjska");

        var seznam = Vsebina(await _controller.Isci(null, null, null));

        Assert.AreEqual(2, seznam.Count);
        Assert.AreEqual("Celje", seznam[0].Mesto);
    }

    [TestMethod]
    public async Task Test_Isci_PoNazivu_NajdeLokacijo()
    {
        DodajLokacijo(_db, "UKC Maribor", "Maribor");
        DodajLokacijo(_db, "SB Celje", "Celje");

        var seznam = Vsebina(await _controller.Isci("UKC", null, null));

        Assert.AreEqual(1, seznam.Count);
        Assert.AreEqual("UKC Maribor", seznam[0].Naziv);
    }

    [TestMethod]
    public async Task Test_Isci_FilterMestoInRegija_VrneSamoUstrezne()
    {
        DodajLokacijo(_db, "A", "Maribor", "Podravska");
        DodajLokacijo(_db, "B", "Ptuj", "Podravska");
        DodajLokacijo(_db, "C", "Celje", "Savinjska");

        Assert.AreEqual(1, Vsebina(await _controller.Isci(null, "Maribor", null)).Count);
        Assert.AreEqual(2, Vsebina(await _controller.Isci(null, null, "Podravska")).Count);
    }

    [TestMethod]
    public async Task Test_Isci_BrezZadetkov_VrnePrazenSeznam()
    {
        DodajLokacijo(_db);

        var rezultat = await _controller.Isci("NeobstojecaLokacija", null, null);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(0, Vsebina(rezultat).Count);
    }

    // ---------- #10 Podrobnosti ----------

    [TestMethod]
    public async Task Test_GetById_Obstojeca_VrnePodrobnostiSSamoPrihodnjimiProstimiTermini()
    {
        var lokacija = DodajLokacijo(_db);
        var zdravnik = DodajZdravnika(_db);
        DodajTermin(_db, zdravnik, lokacija, DateTime.UtcNow.AddDays(3), prostaMesta: 5);    // ✔ prihodnji, prost
        DodajTermin(_db, zdravnik, lokacija, DateTime.UtcNow.AddDays(-3), prostaMesta: 5);   // ✘ pretekel
        DodajTermin(_db, zdravnik, lokacija, DateTime.UtcNow.AddDays(5), prostaMesta: 0);    // ✘ poln

        var rezultat = await _controller.GetById(lokacija.Id);

        Assert.AreEqual(200, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual(lokacija.Naziv, dto.Naziv);
        Assert.AreEqual(1, dto.SteviloPrihodnjihTerminov);
        Assert.AreEqual("Marko Zupan", dto.PrihodnjiTermini[0].Zdravnik);
    }

    [TestMethod]
    public async Task Test_GetById_Neobstojeca_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.GetById(999)));
    }

    // ---------- Dodajanje / urejanje / brisanje ----------

    [TestMethod]
    public async Task Test_Ustvari_VeljavniPodatki_VrneCreated()
    {
        var rezultat = await _controller.Ustvari(NovaLokacija());

        Assert.AreEqual(201, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual("Kranj", dto.Mesto);          // presledki odstranjeni
        Assert.AreEqual(1, await _db.Lokacije.CountAsync());
    }

    [TestMethod]
    public async Task Test_Uredi_Obstojeca_VrneNoContentInShrani()
    {
        var lokacija = DodajLokacijo(_db);

        var rezultat = await _controller.Uredi(lokacija.Id, NovaLokacija("Dvorana B"));

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual("Dvorana B", (await _db.Lokacije.FindAsync(lokacija.Id))!.Prostor);
    }

    [TestMethod]
    public async Task Test_Uredi_Neobstojeca_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.Uredi(999, NovaLokacija())));
    }

    [TestMethod]
    public async Task Test_Izbrisi_LokacijaBrezTerminov_VrneNoContent()
    {
        var lokacija = DodajLokacijo(_db);

        Assert.AreEqual(204, Status(await _controller.Izbrisi(lokacija.Id)));
        Assert.AreEqual(0, await _db.Lokacije.CountAsync());
    }

    [TestMethod]
    public async Task Test_Izbrisi_Neobstojeca_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.Izbrisi(999)));
    }

    [TestMethod]
    public async Task Test_Izbrisi_LokacijaSTermini_VrneConflict()
    {
        var lokacija = DodajLokacijo(_db);
        DodajTermin(_db, DodajZdravnika(_db), lokacija, DateTime.UtcNow.AddDays(1));

        Assert.AreEqual(409, Status(await _controller.Izbrisi(lokacija.Id)));
        Assert.AreEqual(1, await _db.Lokacije.CountAsync());
    }

    [TestMethod]
    public async Task Test_Izbrisi_LokacijaZZabelezenimiDarovanji_VrneConflict()
    {
        var lokacija = DodajLokacijo(_db);
        _db.Darovanja.Add(new Models.Darovanje
        {
            KrvodajalecId = DodajKrvodajalca(_db).Id,
            DatumDarovanja = new DateOnly(2026, 1, 15),
            LokacijaDarovanjaId = lokacija.Id,
            Status = Models.StatusiDarovanja.Opravljeno
        });
        _db.SaveChanges();

        Assert.AreEqual(409, Status(await _controller.Izbrisi(lokacija.Id)));
        Assert.AreEqual(1, await _db.Lokacije.CountAsync());
    }
}
