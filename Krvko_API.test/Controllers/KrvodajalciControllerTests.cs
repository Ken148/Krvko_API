using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Microsoft.EntityFrameworkCore;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #3 Krvna skupina, #5 Kontaktna številka, #8 Pregled in urejanje krvodajalcev
[TestClass]
public class KrvodajalciControllerTests
{
    private KrvkoDbContext _db = null!;
    private KrvodajalciController _controller = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new KrvodajalciController(_db));
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    private static KrvodajalecUrediDto VeljavnoUrejanje(string? krvnaSkupina = "B-", DateOnly? rojen = null)
        => new(" Ana ", " Kovač ", " +386 41 555 666 ", "Z", rojen ?? new DateOnly(1990, 1, 1), krvnaSkupina);

    // ---------- #8 Pregled ----------

    [TestMethod]
    public async Task Test_GetAll_BrezFiltrov_VrneVseRazvrscenePoPriimku()
    {
        DodajKrvodajalca(_db, "a@krvko.si", priimek: "Zupan");
        DodajKrvodajalca(_db, "b@krvko.si", priimek: "Abram");

        var seznam = Vsebina(await _controller.GetAll(null, null, null));

        Assert.AreEqual(2, seznam.Count);
        Assert.AreEqual("Abram", seznam[0].Priimek);
    }

    [TestMethod]
    public async Task Test_GetAll_FilterKrvnaSkupina_VrneSamoUstrezne()
    {
        DodajKrvodajalca(_db, "a@krvko.si", krvnaSkupina: "0-");
        DodajKrvodajalca(_db, "b@krvko.si", krvnaSkupina: "A+");

        var seznam = Vsebina(await _controller.GetAll("0-", null, null));

        Assert.AreEqual(1, seznam.Count);
        Assert.AreEqual("0-", seznam[0].KrvnaSkupina);
    }

    [TestMethod]
    public async Task Test_GetAll_FilterIskanje_NajdePoImenuPriimkuAliEposti()
    {
        DodajKrvodajalca(_db, "ana@krvko.si", ime: "Ana", priimek: "Novak");
        DodajKrvodajalca(_db, "bor@krvko.si", ime: "Bor", priimek: "Kranjc");

        Assert.AreEqual(1, Vsebina(await _controller.GetAll(null, "Novak", null)).Count);
        Assert.AreEqual(1, Vsebina(await _controller.GetAll(null, "bor@", null)).Count);
    }

    [TestMethod]
    public async Task Test_GetAll_FilterAktiven_VrneSamoAktivne()
    {
        DodajKrvodajalca(_db, "a@krvko.si", aktiven: true);
        DodajKrvodajalca(_db, "b@krvko.si", aktiven: false);

        var seznam = Vsebina(await _controller.GetAll(null, null, true));

        Assert.AreEqual(1, seznam.Count);
        Assert.IsTrue(seznam[0].Aktiven);
    }

    [TestMethod]
    public async Task Test_GetById_Obstojec_VrneOk()
    {
        var k = DodajKrvodajalca(_db, "ana@krvko.si");

        var rezultat = await _controller.GetById(k.Id);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual("ana@krvko.si", Vsebina(rezultat).Email);
    }

    [TestMethod]
    public async Task Test_GetById_Neobstojec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.GetById(999)));
    }

    // ---------- #8 Urejanje ----------

    [TestMethod]
    public async Task Test_Uredi_VeljavniPodatki_VrneNoContentInShrani()
    {
        var k = DodajKrvodajalca(_db);

        var rezultat = await _controller.Uredi(k.Id, VeljavnoUrejanje());

        Assert.AreEqual(204, Status(rezultat));
        var shranjen = await _db.Krvodajalci.FindAsync(k.Id);
        Assert.AreEqual("Kovač", shranjen!.Priimek);
        Assert.AreEqual("B-", shranjen.KrvnaSkupina);
        Assert.AreEqual("+386 41 555 666", shranjen.Telefon);
    }

    [TestMethod]
    public async Task Test_Uredi_NeobstojecKrvodajalec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.Uredi(999, VeljavnoUrejanje())));
    }

    [TestMethod]
    public async Task Test_Uredi_NeveljavnaKrvnaSkupina_VrneBadRequest()
    {
        var k = DodajKrvodajalca(_db);

        Assert.AreEqual(400, Status(await _controller.Uredi(k.Id, VeljavnoUrejanje(krvnaSkupina: "C+"))));
    }

    [TestMethod]
    public async Task Test_Uredi_Mladoletnik_VrneBadRequest()
    {
        var k = DodajKrvodajalca(_db);
        var mlad = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-10);

        Assert.AreEqual(400, Status(await _controller.Uredi(k.Id, VeljavnoUrejanje(rojen: mlad))));
    }

    // ---------- #8 Aktivacija / deaktivacija ----------

    [TestMethod]
    public async Task Test_SpremeniStatus_Deaktivacija_VrneNoContentInDeaktivira()
    {
        var k = DodajKrvodajalca(_db);

        var rezultat = await _controller.SpremeniStatus(k.Id, new StatusRacunaDto(false));

        Assert.AreEqual(204, Status(rezultat));
        Assert.IsFalse((await _db.Uporabniki.FindAsync(k.UporabnikId))!.Aktiven);
    }

    [TestMethod]
    public async Task Test_SpremeniStatus_Neobstojec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.SpremeniStatus(999, new StatusRacunaDto(true))));
    }

    // ---------- #3 Krvna skupina ----------

    [TestMethod]
    public async Task Test_SpremeniKrvnoSkupino_Veljavna_VrneNoContentInShrani()
    {
        var k = DodajKrvodajalca(_db, krvnaSkupina: null);

        var rezultat = await _controller.SpremeniKrvnoSkupino(k.Id, new KrvnaSkupinaDto("AB-"));

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual("AB-", (await _db.Krvodajalci.FindAsync(k.Id))!.KrvnaSkupina);
    }

    // Pogoj #3: "Preveri z vsako od osmih krvnih skupin"
    // [DataRow] požene isti test 8-krat, vsakič z drugo krvno skupino
    [TestMethod]
    [DataRow("A+")] [DataRow("A-")] [DataRow("B+")] [DataRow("B-")]
    [DataRow("AB+")] [DataRow("AB-")] [DataRow("0+")] [DataRow("0-")]
    public async Task Test_SpremeniKrvnoSkupino_VsakaOdOsmihSkupin_VrneNoContentInShrani(string skupina)
    {
        var k = DodajKrvodajalca(_db, krvnaSkupina: null);

        var rezultat = await _controller.SpremeniKrvnoSkupino(k.Id, new KrvnaSkupinaDto(skupina));

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual(skupina, (await _db.Krvodajalci.FindAsync(k.Id))!.KrvnaSkupina);
    }

    // Pogoj #3: "Preveri s spremembo že vnesene krvne skupine"
    [TestMethod]
    public async Task Test_SpremeniKrvnoSkupino_SpremembaObstojece_VrneNoContentInZamenja()
    {
        var k = DodajKrvodajalca(_db, krvnaSkupina: "A+");

        var rezultat = await _controller.SpremeniKrvnoSkupino(k.Id, new KrvnaSkupinaDto("0-"));

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual("0-", (await _db.Krvodajalci.FindAsync(k.Id))!.KrvnaSkupina);
    }

    [TestMethod]
    public async Task Test_SpremeniKrvnoSkupino_Neobstojec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.SpremeniKrvnoSkupino(999, new KrvnaSkupinaDto("A+"))));
    }

    // ---------- #5 Telefon ----------

    [TestMethod]
    public async Task Test_SpremeniTelefon_Veljaven_VrneNoContentInShrani()
    {
        var k = DodajKrvodajalca(_db);

        var rezultat = await _controller.SpremeniTelefon(k.Id, new TelefonDto(" +386 31 999 888 "));

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual("+386 31 999 888", (await _db.Krvodajalci.FindAsync(k.Id))!.Telefon);
    }

    [TestMethod]
    public async Task Test_SpremeniTelefon_Neobstojec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.SpremeniTelefon(999, new TelefonDto("+386 31 999 888"))));
    }
}
