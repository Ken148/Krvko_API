using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #4 Sprememba e-pošte
[TestClass]
public class UporabnikiControllerTests
{
    private KrvkoDbContext _db = null!;
    private UporabnikiController _controller = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new UporabnikiController(_db));
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    [TestMethod]
    public async Task Test_GetById_ObstojecUporabnik_VrneOk()
    {
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");

        var rezultat = await _controller.GetById(k.UporabnikId);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual("ana@krvko.si", Vsebina(rezultat).Email);
    }

    [TestMethod]
    public async Task Test_GetById_NeobstojecUporabnik_VrneNotFound()
    {
        var rezultat = await _controller.GetById(999);

        Assert.AreEqual(404, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_SpremeniEmail_VeljavniPodatki_VrneNoContentInShrani()
    {
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");

        var rezultat = await _controller.SpremeniEmail(k.UporabnikId, new SpremembaEmailDto(" Nova@Krvko.si ", Geslo));

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual("nova@krvko.si", (await _db.Uporabniki.FindAsync(k.UporabnikId))!.Email);
    }

    [TestMethod]
    public async Task Test_SpremeniEmail_NeobstojecUporabnik_VrneNotFound()
    {
        var rezultat = await _controller.SpremeniEmail(999, new SpremembaEmailDto("nova@krvko.si", Geslo));

        Assert.AreEqual(404, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_SpremeniEmail_NapacnoGeslo_VrneUnauthorized()
    {
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");

        var rezultat = await _controller.SpremeniEmail(k.UporabnikId, new SpremembaEmailDto("nova@krvko.si", "NapacnoGeslo1"));

        Assert.AreEqual(401, Status(rezultat));
        Assert.AreEqual("ana@krvko.si", (await _db.Uporabniki.FindAsync(k.UporabnikId))!.Email);   // ni spremenjeno
    }

    [TestMethod]
    public async Task Test_SpremeniEmail_EnakaKotTrenutna_VrneBadRequest()
    {
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");

        var rezultat = await _controller.SpremeniEmail(k.UporabnikId, new SpremembaEmailDto("ANA@krvko.si", Geslo));

        Assert.AreEqual(400, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_SpremeniEmail_ZasedenaEposta_VrneConflict()
    {
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");
        DodajKrvodajalca(_db, email: "bor@krvko.si", ime: "Bor");

        var rezultat = await _controller.SpremeniEmail(k.UporabnikId, new SpremembaEmailDto("bor@krvko.si", Geslo));

        Assert.AreEqual(409, Status(rezultat));
    }
}
