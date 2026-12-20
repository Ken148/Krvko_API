using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.EntityFrameworkCore;
using Models;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

[TestClass]
public class NujniVpoklicTests
{
    private KrvkoDbContext _db = null!;
    private VpokliciController _controller = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Prijavi(Pripravi(new VpokliciController(_db)), 1, Vloge.Admin);
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    private async Task<NujniVpoklicDto> Ustvari(string skupina, string sporocilo = "Primanjkuje krvi, pridite čim prej.")
        => Vsebina(await _controller.Ustvari(new NujniVpoklicUstvariDto(skupina, sporocilo)));

    private async Task<List<ObvestiloDto>> ObvestilaOd(Krvodajalec k)
    {
        var c = Prijavi(Pripravi(new ObvestilaController(_db)), k.UporabnikId, Vloge.Krvodajalec);
        return Vsebina(await c.GetMoja(null));
    }

    [TestMethod]
    public async Task Test_Vpoklic_AktivenZaMojoSkupino_ObvestiloPrejeto()
    {
        var ana = DodajKrvodajalca(_db, "ana@krvko.si", krvnaSkupina: "0-");

        var rezultat = await _controller.Ustvari(new NujniVpoklicUstvariDto("0-", "Primanjkuje krvi skupine 0-."));

        Assert.AreEqual(201, Status(rezultat));
        var vpoklic = Vsebina(rezultat);
        Assert.IsTrue(vpoklic.Aktiven);
        Assert.AreEqual(1, vpoklic.ObvescenihKrvodajalcev);

        var obvestila = await ObvestilaOd(ana);
        Assert.AreEqual(1, obvestila.Count);
        Assert.AreEqual(vpoklic.Id, obvestila[0].NujniVpoklicId);
        Assert.IsNull(obvestila[0].TerminId);
        Assert.IsFalse(obvestila[0].Prebrano);
        StringAssert.Contains(obvestila[0].Vsebina, "0-");
        StringAssert.Contains(obvestila[0].Vsebina, "Primanjkuje krvi skupine 0-.");
    }

    [TestMethod]
    public async Task Test_Vpoklic_DrugaKrvnaSkupina_BrezObvestila()
    {
        var ana = DodajKrvodajalca(_db, "ana@krvko.si", krvnaSkupina: "A+");
        var brez = DodajKrvodajalca(_db, "brez@krvko.si", ime: "Brez", krvnaSkupina: null);

        var vpoklic = await Ustvari("0-");

        Assert.AreEqual(0, vpoklic.ObvescenihKrvodajalcev);
        Assert.AreEqual(0, (await ObvestilaOd(ana)).Count);
        Assert.AreEqual(0, (await ObvestilaOd(brez)).Count);
    }

    [TestMethod]
    public async Task Test_Vpoklic_ObvesceniSamoUstrezniInAktivni()
    {
        var ana = DodajKrvodajalca(_db, "ana@krvko.si", krvnaSkupina: "B+");
        var bor = DodajKrvodajalca(_db, "bor@krvko.si", ime: "Bor", krvnaSkupina: "B+");
        DodajKrvodajalca(_db, "cene@krvko.si", ime: "Cene", krvnaSkupina: "B+", aktiven: false);
        DodajKrvodajalca(_db, "dana@krvko.si", ime: "Dana", krvnaSkupina: "B-");

        var vpoklic = await Ustvari("B+");

        Assert.AreEqual(2, vpoklic.ObvescenihKrvodajalcev);
        var prejemniki = await _db.Obvestila.Select(o => o.UporabnikId).ToListAsync();
        CollectionAssert.AreEquivalent(new[] { ana.UporabnikId, bor.UporabnikId }, prejemniki);
    }

    [TestMethod]
    public async Task Test_Vpoklic_Zakljucen_BrezNovihObvestil()
    {
        var ana = DodajKrvodajalca(_db, "ana@krvko.si", krvnaSkupina: "AB-");
        var vpoklic = await Ustvari("AB-");

        var zakljucen = await _controller.Zakljuci(vpoklic.Id);
        Assert.AreEqual(200, Status(zakljucen));
        Assert.IsFalse(Vsebina(zakljucen).Aktiven);
        Assert.IsNotNull(Vsebina(zakljucen).ZakljucenOb);

        var bor = DodajKrvodajalca(_db, "bor@krvko.si", ime: "Bor", krvnaSkupina: "AB-");
        var ponovno = await _controller.PonovnoObvesti(vpoklic.Id);

        Assert.AreEqual(409, Status(ponovno));
        Assert.AreEqual(1, (await ObvestilaOd(ana)).Count);
        Assert.AreEqual(0, (await ObvestilaOd(bor)).Count);
        Assert.AreEqual(1, await _db.Obvestila.CountAsync());
    }

    [TestMethod]
    public async Task Test_Vpoklic_PonovnoObvesti_SamoNovimKrvodajalcem()
    {
        var ana = DodajKrvodajalca(_db, "ana@krvko.si", krvnaSkupina: "A-");
        var vpoklic = await Ustvari("A-");
        var bor = DodajKrvodajalca(_db, "bor@krvko.si", ime: "Bor", krvnaSkupina: "A-");

        var rezultat = await _controller.PonovnoObvesti(vpoklic.Id);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(1, Vsebina(rezultat).ObvescenihKrvodajalcev);
        Assert.AreEqual(1, (await ObvestilaOd(ana)).Count);
        Assert.AreEqual(1, (await ObvestilaOd(bor)).Count);
    }

    [TestMethod]
    public async Task Test_Vpoklic_ZeZakljucen_VrneConflict()
    {
        var vpoklic = await Ustvari("0+");
        await _controller.Zakljuci(vpoklic.Id);

        Assert.AreEqual(409, Status(await _controller.Zakljuci(vpoklic.Id)));
    }

    [TestMethod]
    public async Task Test_Vpoklic_Neobstojec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.Zakljuci(9999)));
        Assert.AreEqual(404, Status(await _controller.PonovnoObvesti(9999)));
    }

    [TestMethod]
    public async Task Test_Vpoklic_PraznoSporocilo_VrneBadRequest()
    {
        var rezultat = await _controller.Ustvari(new NujniVpoklicUstvariDto("0+", "   "));

        Assert.AreEqual(400, Status(rezultat));
        Assert.AreEqual(0, await _db.NujniVpoklici.CountAsync());
    }

    [TestMethod]
    public async Task Test_Vpoklic_Seznam_FiltriraPoStanju()
    {
        var prvi = await Ustvari("0+");
        var drugi = await Ustvari("0-");
        await _controller.Zakljuci(prvi.Id);

        var aktivni = Vsebina(await _controller.GetAll(true));
        var zakljuceni = Vsebina(await _controller.GetAll(false));
        var vsi = Vsebina(await _controller.GetAll(null));

        Assert.AreEqual(drugi.Id, aktivni.Single().Id);
        Assert.AreEqual(prvi.Id, zakljuceni.Single().Id);
        Assert.AreEqual(2, vsi.Count);
    }
}
