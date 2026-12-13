using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.EntityFrameworkCore;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #6 Dodajanje zdravnika in #7 Urejanje zdravnika
[TestClass]
public class ZdravnikiControllerTests
{
    private KrvkoDbContext _db = null!;
    private ZdravnikiController _controller = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new ZdravnikiController(_db));
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    private static ZdravnikUstvariDto NovZdravnik(string email = "Marko@Krvko.si", string licenca = " LIC-100 ")
        => new(email, Geslo, " Marko ", " Zupan ", licenca);

    // ---------- Pregled ----------

    [TestMethod]
    public async Task Test_GetAll_VrneVseZdravnike()
    {
        DodajZdravnika(_db, "a@krvko.si", "LIC-1");
        DodajZdravnika(_db, "b@krvko.si", "LIC-2");

        var seznam = Vsebina(await _controller.GetAll());

        Assert.AreEqual(2, seznam.Count);
    }

    [TestMethod]
    public async Task Test_GetById_Obstojec_VrneOk()
    {
        var z = DodajZdravnika(_db);

        var rezultat = await _controller.GetById(z.Id);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual("LIC-1", Vsebina(rezultat).StLicence);
    }

    [TestMethod]
    public async Task Test_GetById_Neobstojec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.GetById(999)));
    }

    // ---------- #6 Dodajanje ----------

    [TestMethod]
    public async Task Test_Ustvari_VeljavniPodatki_VrneCreatedInUstvariRacun()
    {
        var rezultat = await _controller.Ustvari(NovZdravnik());

        Assert.AreEqual(201, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual("marko@krvko.si", dto.Email);
        Assert.AreEqual("LIC-100", dto.StLicence);

        var zdravnik = await _db.Zdravniki.Include(z => z.Uporabnik).SingleAsync();
        Assert.IsTrue(Pomocniki.PreveriGeslo(zdravnik.Uporabnik, Geslo));   // zdravnik se lahko prijavi
    }

    [TestMethod]
    public async Task Test_Ustvari_ObstojecaEposta_VrneConflict()
    {
        DodajKrvodajalca(_db, email: "marko@krvko.si");

        Assert.AreEqual(409, Status(await _controller.Ustvari(NovZdravnik())));
    }

    [TestMethod]
    public async Task Test_Ustvari_ObstojecaLicenca_VrneConflict()
    {
        DodajZdravnika(_db, "drug@krvko.si", "LIC-100");

        Assert.AreEqual(409, Status(await _controller.Ustvari(NovZdravnik())));
        Assert.AreEqual(1, await _db.Zdravniki.CountAsync());
    }

    // ---------- #7 Urejanje ----------

    [TestMethod]
    public async Task Test_Uredi_SpremembaImenaInEposte_VrneNoContentInShrani()
    {
        var z = DodajZdravnika(_db, "zdravnik@krvko.si");

        var rezultat = await _controller.Uredi(z.Id, new ZdravnikUrediDto(" Nov@Krvko.si ", "Matej", "Horvat", "LIC-1"));

        Assert.AreEqual(204, Status(rezultat));
        var shranjen = await _db.Zdravniki.Include(x => x.Uporabnik).SingleAsync();
        Assert.AreEqual("Matej", shranjen.Ime);
        Assert.AreEqual("Horvat", shranjen.Priimek);
        Assert.AreEqual("nov@krvko.si", shranjen.Uporabnik.Email);   // e-pošta spremenjena in poenotena
    }

    [TestMethod]
    public async Task Test_Uredi_Neobstojec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.Uredi(999, new ZdravnikUrediDto("x@krvko.si", "A", "B", "LIC-X"))));
    }

    [TestMethod]
    public async Task Test_Uredi_EpostaDrugegaUporabnika_VrneConflict()
    {
        var z = DodajZdravnika(_db, "zdravnik@krvko.si");
        DodajKrvodajalca(_db, email: "ana@krvko.si");

        Assert.AreEqual(409, Status(await _controller.Uredi(z.Id, new ZdravnikUrediDto("ana@krvko.si", "Marko", "Zupan", "LIC-1"))));
    }

    [TestMethod]
    public async Task Test_Uredi_LicencaDrugegaZdravnika_VrneConflict()
    {
        var z = DodajZdravnika(_db, "a@krvko.si", "LIC-1");
        DodajZdravnika(_db, "b@krvko.si", "LIC-2");

        Assert.AreEqual(409, Status(await _controller.Uredi(z.Id, new ZdravnikUrediDto("a@krvko.si", "Marko", "Zupan", "LIC-2"))));
    }

    // ---------- Brisanje ----------

    [TestMethod]
    public async Task Test_Izbrisi_ZdravnikBrezTerminov_VrneNoContentInIzbriseTudiRacun()
    {
        var z = DodajZdravnika(_db);

        var rezultat = await _controller.Izbrisi(z.Id);

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual(0, await _db.Zdravniki.CountAsync());
        Assert.AreEqual(0, await _db.Uporabniki.CountAsync());
    }

    [TestMethod]
    public async Task Test_Izbrisi_Neobstojec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.Izbrisi(999)));
    }

    [TestMethod]
    public async Task Test_Izbrisi_ZdravnikSTermini_VrneConflict()
    {
        var z = DodajZdravnika(_db);
        DodajTermin(_db, z, DodajLokacijo(_db), DateTime.UtcNow.AddDays(7));

        Assert.AreEqual(409, Status(await _controller.Izbrisi(z.Id)));
        Assert.AreEqual(1, await _db.Zdravniki.CountAsync());
    }
}
