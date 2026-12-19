using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Microsoft.EntityFrameworkCore;
using Models;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #13 (priprava): dodelitev lokacij zdravniku
[TestClass]
public class ZdravnikLokacijeControllerTests
{
    private KrvkoDbContext _db = null!;
    private ZdravnikLokacijeController _controller = null!;

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new ZdravnikLokacijeController(_db));
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    private void Dodeli(Zdravnik z, LokacijaDarovanja l)
    {
        _db.ZdravnikLokacije.Add(new ZdravnikLokacija { ZdravnikId = z.Id, LokacijaDarovanjaId = l.Id });
        _db.SaveChanges();
    }

    private List<int> DodeljeneIds(int zdravnikId) =>
        _db.ZdravnikLokacije.Where(zl => zl.ZdravnikId == zdravnikId)
            .Select(zl => zl.LokacijaDarovanjaId).ToList();

    private void NovTermin(Zdravnik z, LokacijaDarovanja l, DateTime cas)
    {
        _db.Termini.Add(new Termin { ZdravnikId = z.Id, LokacijaDarovanjaId = l.Id, DatumCasDogodka = cas, ProstaMesta = 5 });
        _db.SaveChanges();
    }

    // ---------- GET ----------

    [TestMethod]
    public async Task Test_GetAll_ZdravnikSLokacijami_VrneLokacijeRazvrscenePoMestu()
    {
        var z = DodajZdravnika(_db);
        var b = DodajLokacijo(_db, "B", "TestMestoB");
        var a = DodajLokacijo(_db, "A", "TestMestoA");
        DodajLokacijo(_db, "C", "TestMestoC");   // ni dodeljena
        Dodeli(z, b);
        Dodeli(z, a);

        var rezultat = await _controller.GetAll(z.Id);

        Assert.AreEqual(200, Status(rezultat));
        var seznam = Vsebina(rezultat);
        Assert.AreEqual(2, seznam.Count);
        Assert.AreEqual(a.Id, seznam[0].Id);
        Assert.AreEqual(b.Id, seznam[1].Id);
    }

    [TestMethod]
    public async Task Test_GetAll_ZdravnikBrezLokacij_VrnePrazenSeznam()
    {
        var z = DodajZdravnika(_db);

        Assert.AreEqual(0, Vsebina(await _controller.GetAll(z.Id)).Count);
    }

    [TestMethod]
    public async Task Test_GetAll_NeobstojecZdravnik_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.GetAll(999)));
    }

    // ---------- PUT ----------

    [TestMethod]
    public async Task Test_Nastavi_NoveLokacije_VrneNoContentInShrani()
    {
        var z = DodajZdravnika(_db);
        var a = DodajLokacijo(_db, "A", "TestMestoA");
        var b = DodajLokacijo(_db, "B", "TestMestoB");

        var rezultat = await _controller.Nastavi(z.Id, new ZdravnikLokacijeDto(new List<int> { a.Id, b.Id }));

        Assert.AreEqual(204, Status(rezultat));
        CollectionAssert.AreEquivalent(new[] { a.Id, b.Id }, DodeljeneIds(z.Id));
    }

    [TestMethod]
    public async Task Test_Nastavi_Zamenjava_OdstraniStareInDodaNove()
    {
        var z = DodajZdravnika(_db);
        var a = DodajLokacijo(_db, "A", "TestMestoA");
        var b = DodajLokacijo(_db, "B", "TestMestoB");
        var c = DodajLokacijo(_db, "C", "TestMestoC");
        Dodeli(z, a);
        Dodeli(z, b);

        // a ostane, b odpade, c se doda
        var rezultat = await _controller.Nastavi(z.Id, new ZdravnikLokacijeDto(new List<int> { a.Id, c.Id }));

        Assert.AreEqual(204, Status(rezultat));
        CollectionAssert.AreEquivalent(new[] { a.Id, c.Id }, DodeljeneIds(z.Id));
    }

    [TestMethod]
    public async Task Test_Nastavi_PodvojeniIdji_ShraniJihSamoEnkrat()
    {
        var z = DodajZdravnika(_db);
        var a = DodajLokacijo(_db);

        var rezultat = await _controller.Nastavi(z.Id, new ZdravnikLokacijeDto(new List<int> { a.Id, a.Id }));

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual(1, DodeljeneIds(z.Id).Count);
    }

    [TestMethod]
    public async Task Test_Nastavi_PrazenSeznam_OdstraniVseLokacije()
    {
        var z = DodajZdravnika(_db);
        Dodeli(z, DodajLokacijo(_db));

        var rezultat = await _controller.Nastavi(z.Id, new ZdravnikLokacijeDto(new List<int>()));

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual(0, DodeljeneIds(z.Id).Count);
    }

    [TestMethod]
    public async Task Test_Nastavi_NeobstojecaLokacija_VrneBadRequest()
    {
        var z = DodajZdravnika(_db);
        var a = DodajLokacijo(_db);

        var rezultat = await _controller.Nastavi(z.Id, new ZdravnikLokacijeDto(new List<int> { a.Id, 999 }));

        Assert.AreEqual(400, Status(rezultat));
        Assert.AreEqual(0, DodeljeneIds(z.Id).Count);   // nič ni bilo shranjeno
    }

    [TestMethod]
    public async Task Test_Nastavi_NeobstojecZdravnik_VrneNotFound()
    {
        var a = DodajLokacijo(_db);

        Assert.AreEqual(404, Status(await _controller.Nastavi(999, new ZdravnikLokacijeDto(new List<int> { a.Id }))));
    }

    [TestMethod]
    public async Task Test_Nastavi_OdvzemLokacijeSPrihodnjimiTermini_VrneConflict()
    {
        var z = DodajZdravnika(_db);
        var a = DodajLokacijo(_db);
        Dodeli(z, a);
        NovTermin(z, a, DateTime.UtcNow.AddDays(10));

        var rezultat = await _controller.Nastavi(z.Id, new ZdravnikLokacijeDto(new List<int>()));

        Assert.AreEqual(409, Status(rezultat));
        Assert.AreEqual(1, DodeljeneIds(z.Id).Count);   // lokacija je ostala
    }

    [TestMethod]
    public async Task Test_Nastavi_OdvzemLokacijeSSamoPreteklimiTermini_VrneNoContent()
    {
        var z = DodajZdravnika(_db);
        var a = DodajLokacijo(_db);
        Dodeli(z, a);
        NovTermin(z, a, DateTime.UtcNow.AddDays(-10));

        var rezultat = await _controller.Nastavi(z.Id, new ZdravnikLokacijeDto(new List<int>()));

        Assert.AreEqual(204, Status(rezultat));
        Assert.AreEqual(0, DodeljeneIds(z.Id).Count);
    }
}