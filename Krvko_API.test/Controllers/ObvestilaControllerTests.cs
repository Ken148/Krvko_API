using System.Reflection;
using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Models;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

[TestClass]
public class ObvestilaControllerTests
{
    private KrvkoDbContext _db = null!;
    private ObvestilaController _controller = null!;
    private Krvodajalec _krvodajalec = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _krvodajalec = DodajKrvodajalca(_db);
        _controller = Prijavi(Pripravi(new ObvestilaController(_db)), _krvodajalec.UporabnikId, Vloge.Krvodajalec);
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    private Obvestilo DodajObvestilo(int uporabnikId, string vsebina, DateTime poslanoOb, bool prebrano = false)
    {
        var o = new Obvestilo { UporabnikId = uporabnikId, Vsebina = vsebina, PoslanoOb = poslanoOb, Prebrano = prebrano };
        _db.Obvestila.Add(o);
        _db.SaveChanges();
        return o;
    }

    [TestMethod]
    public async Task Test_GetMoja_UporabnikBrezObvestil_VrnePrazenSeznam()
    {
        var rezultat = await _controller.GetMoja(null);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(0, Vsebina(rezultat).Count);
    }

    [TestMethod]
    public async Task Test_GetMoja_VecObvestil_RazvrscenaPoDatumuNajnovejsaNajprej()
    {
        var zdaj = DateTime.UtcNow;
        DodajObvestilo(_krvodajalec.UporabnikId, "Srednje", zdaj.AddDays(-2));
        DodajObvestilo(_krvodajalec.UporabnikId, "Najnovejše", zdaj.AddHours(-1));
        DodajObvestilo(_krvodajalec.UporabnikId, "Najstarejše", zdaj.AddDays(-10));

        var seznam = Vsebina(await _controller.GetMoja(null));

        CollectionAssert.AreEqual(
            new[] { "Najnovejše", "Srednje", "Najstarejše" },
            seznam.Select(o => o.Vsebina).ToArray());
    }

    [TestMethod]
    public async Task Test_GetMoja_IstiCas_RazvrscenaPoIdNajnovejsaNajprej()
    {
        var cas = DateTime.UtcNow;
        var prvo = DodajObvestilo(_krvodajalec.UporabnikId, "Prvo", cas);
        var drugo = DodajObvestilo(_krvodajalec.UporabnikId, "Drugo", cas);

        var seznam = Vsebina(await _controller.GetMoja(null));

        Assert.AreEqual(drugo.Id, seznam[0].Id);
        Assert.AreEqual(prvo.Id, seznam[1].Id);
    }

    [TestMethod]
    public async Task Test_GetMoja_VrneSamoObvestilaPrijavljenegaUporabnika()
    {
        var drug = DodajKrvodajalca(_db, email: "miha@krvko.si", ime: "Miha");
        DodajObvestilo(_krvodajalec.UporabnikId, "Moje", DateTime.UtcNow);
        DodajObvestilo(drug.UporabnikId, "Tuje", DateTime.UtcNow);

        var seznam = Vsebina(await _controller.GetMoja(null));

        Assert.AreEqual(1, seznam.Count);
        Assert.AreEqual("Moje", seznam[0].Vsebina);
    }

    [TestMethod]
    public async Task Test_GetMoja_FilterPrebrano_VrneSamoUstrezna()
    {
        DodajObvestilo(_krvodajalec.UporabnikId, "Prebrano", DateTime.UtcNow, prebrano: true);
        DodajObvestilo(_krvodajalec.UporabnikId, "Neprebrano", DateTime.UtcNow);

        var neprebrana = Vsebina(await _controller.GetMoja(false));
        var prebrana = Vsebina(await _controller.GetMoja(true));

        Assert.AreEqual("Neprebrano", neprebrana.Single().Vsebina);
        Assert.AreEqual("Prebrano", prebrana.Single().Vsebina);
    }

    [TestMethod]
    public async Task Test_GetMoja_ZetonBrezId_VrneUnauthorized()
    {
        var controller = Pripravi(new ObvestilaController(_db));

        Assert.AreEqual(401, Status(await controller.GetMoja(null)));
    }

    [TestMethod]
    public async Task Test_OznaciPrebrano_LastnoObvestilo_VrneNoContentInShrani()
    {
        var o = DodajObvestilo(_krvodajalec.UporabnikId, "Novo", DateTime.UtcNow);

        var rezultat = await _controller.OznaciPrebrano(o.Id);

        Assert.AreEqual(204, Status(rezultat));
        Assert.IsTrue((await _db.Obvestila.FindAsync(o.Id))!.Prebrano);
    }

    [TestMethod]
    public async Task Test_OznaciPrebrano_ZePrebrano_VrneNoContent()
    {
        var o = DodajObvestilo(_krvodajalec.UporabnikId, "Staro", DateTime.UtcNow, prebrano: true);

        Assert.AreEqual(204, Status(await _controller.OznaciPrebrano(o.Id)));
        Assert.IsTrue((await _db.Obvestila.FindAsync(o.Id))!.Prebrano);
    }

    [TestMethod]
    public async Task Test_OznaciPrebrano_TujeObvestilo_VrneForbidden()
    {
        var drug = DodajKrvodajalca(_db, email: "miha@krvko.si", ime: "Miha");
        var o = DodajObvestilo(drug.UporabnikId, "Tuje", DateTime.UtcNow);

        Assert.AreEqual(403, Status(await _controller.OznaciPrebrano(o.Id)));
        Assert.IsFalse((await _db.Obvestila.FindAsync(o.Id))!.Prebrano);
    }

    [TestMethod]
    public async Task Test_OznaciPrebrano_Neobstojece_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.OznaciPrebrano(999)));
    }

    [TestMethod]
    public async Task Test_Poslji_VeljavniPodatki_VrneCreated()
    {
        Prijavi(_controller, 12345, Vloge.Admin);

        var rezultat = await _controller.Poslji(new ObvestiloUstvariDto(_krvodajalec.UporabnikId, "  Pozdravljeni  "));

        Assert.AreEqual(201, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual("Pozdravljeni", dto.Vsebina);
        Assert.IsFalse(dto.Prebrano);
        Assert.AreEqual(_krvodajalec.UporabnikId, (await _db.Obvestila.SingleAsync()).UporabnikId);
    }

    [TestMethod]
    public async Task Test_Poslji_NeobstojecUporabnik_VrneNotFound()
    {
        Prijavi(_controller, 12345, Vloge.Admin);

        Assert.AreEqual(404, Status(await _controller.Poslji(new ObvestiloUstvariDto(999, "Test"))));
    }

    [TestMethod]
    public void Test_ObvestilaController_ZahtevaPrijavo()
    {
        Assert.IsNotNull(typeof(ObvestilaController).GetCustomAttribute<AuthorizeAttribute>());
    }

    [TestMethod]
    public void Test_Poslji_ZahtevaVlogoAdmin()
    {
        var vloge = typeof(ObvestilaController).GetMethod(nameof(ObvestilaController.Poslji))!
            .GetCustomAttribute<AuthorizeAttribute>()?.Roles;

        Assert.AreEqual(Vloge.Admin, vloge);
    }
}
