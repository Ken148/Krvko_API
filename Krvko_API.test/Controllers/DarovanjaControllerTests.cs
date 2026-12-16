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
public class DarovanjaControllerTests
{
    private KrvkoDbContext _db = null!;
    private DarovanjaController _controller = null!;
    private Krvodajalec _krvodajalec = null!;
    private LokacijaDarovanja _lokacija = null!;

    private static DateOnly Danes => Pomocniki.Danes();

    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _krvodajalec = DodajKrvodajalca(_db);
        _lokacija = DodajLokacijo(_db);
        _controller = Prijavi(Pripravi(new DarovanjaController(_db)), _krvodajalec.UporabnikId, Vloge.Krvodajalec);
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    private DarovanjeZapisDto Zapis(DateOnly datum, int? lokacijaId = null)
        => new(datum, lokacijaId ?? _lokacija.Id);

    private Darovanje DodajDarovanjePrekoTermina(DateTime kdaj, string status = StatusiDarovanja.Opravljeno)
    {
        var termin = DodajTermin(_db, DodajZdravnika(_db), _lokacija, kdaj);
        var d = new Darovanje { KrvodajalecId = _krvodajalec.Id, TerminId = termin.Id, Status = status };
        _db.Darovanja.Add(d);
        _db.SaveChanges();
        return d;
    }

    [TestMethod]
    public async Task Test_Zapisi_VeljavenDatumInLokacija_VrneCreated()
    {
        var datum = Danes.AddDays(-10);

        var rezultat = await _controller.Zapisi(_krvodajalec.Id, Zapis(datum));

        Assert.AreEqual(201, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual(datum, dto.Datum);
        Assert.AreEqual(_lokacija.Naziv, dto.Lokacija);
        Assert.AreEqual(StatusiDarovanja.Opravljeno, dto.Status);

        var shranjeno = await _db.Darovanja.SingleAsync();
        Assert.AreEqual(datum, shranjeno.DatumDarovanja);
        Assert.AreEqual(_lokacija.Id, shranjeno.LokacijaDarovanjaId);
        Assert.IsNull(shranjeno.TerminId);
    }

    [TestMethod]
    public async Task Test_Zapisi_DanasnjiDatum_VrneCreated()
    {
        Assert.AreEqual(201, Status(await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes))));
    }

    [TestMethod]
    public async Task Test_Zapisi_DatumVPrihodnosti_VrneBadRequest()
    {
        var rezultat = await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes.AddDays(1)));

        Assert.AreEqual(400, Status(rezultat));
        Assert.AreEqual(0, await _db.Darovanja.CountAsync());
    }

    [TestMethod]
    public async Task Test_Zapisi_PodvojenZapisZaIstiDan_VrneConflict()
    {
        var datum = Danes.AddDays(-5);
        await _controller.Zapisi(_krvodajalec.Id, Zapis(datum));

        var rezultat = await _controller.Zapisi(_krvodajalec.Id, Zapis(datum));

        Assert.AreEqual(409, Status(rezultat));
        Assert.AreEqual(1, await _db.Darovanja.CountAsync());
    }

    [TestMethod]
    public async Task Test_Zapisi_IstiDanKotDarovanjePrekoTermina_VrneConflict()
    {
        var datum = Danes.AddDays(-3);
        DodajDarovanjePrekoTermina(datum.ToDateTime(new TimeOnly(9, 30)));

        Assert.AreEqual(409, Status(await _controller.Zapisi(_krvodajalec.Id, Zapis(datum))));
    }

    [TestMethod]
    public async Task Test_Zapisi_IstiDanKotPreklicanoDarovanje_VrneCreated()
    {
        var datum = Danes.AddDays(-3);
        DodajDarovanjePrekoTermina(datum.ToDateTime(new TimeOnly(9, 30)), StatusiDarovanja.Preklicano);

        Assert.AreEqual(201, Status(await _controller.Zapisi(_krvodajalec.Id, Zapis(datum))));
    }

    [TestMethod]
    public async Task Test_Zapisi_DrugDan_VrneCreated()
    {
        await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes.AddDays(-100)));

        Assert.AreEqual(201, Status(await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes.AddDays(-1)))));
        Assert.AreEqual(2, await _db.Darovanja.CountAsync());
    }

    [TestMethod]
    public async Task Test_Zapisi_IstiDanDrugKrvodajalec_VrneCreated()
    {
        var datum = Danes.AddDays(-2);
        var drug = DodajKrvodajalca(_db, email: "miha@krvko.si", ime: "Miha");
        _db.Darovanja.Add(new Darovanje
        {
            KrvodajalecId = drug.Id, DatumDarovanja = datum,
            LokacijaDarovanjaId = _lokacija.Id, Status = StatusiDarovanja.Opravljeno
        });
        _db.SaveChanges();

        Assert.AreEqual(201, Status(await _controller.Zapisi(_krvodajalec.Id, Zapis(datum))));
    }

    [TestMethod]
    public async Task Test_Zapisi_NeobstojecaLokacija_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes, 999))));
    }

    [TestMethod]
    public async Task Test_Zapisi_NeobstojecKrvodajalec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.Zapisi(999, Zapis(Danes))));
    }

    [TestMethod]
    public async Task Test_Zapisi_ZaTujegaKrvodajalca_VrneForbidden()
    {
        var drug = DodajKrvodajalca(_db, email: "miha@krvko.si", ime: "Miha");

        var rezultat = await _controller.Zapisi(drug.Id, Zapis(Danes));

        Assert.AreEqual(403, Status(rezultat));
        Assert.AreEqual(0, await _db.Darovanja.CountAsync());
    }

    [TestMethod]
    public async Task Test_Zapisi_AdminZaKrvodajalca_VrneCreated()
    {
        Prijavi(_controller, 12345, Vloge.Admin);

        Assert.AreEqual(201, Status(await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes))));
    }

    [TestMethod]
    public async Task Test_GetAll_ZDarovanji_VrneNajnovejsaNajprej()
    {
        await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes.AddDays(-200)));
        DodajDarovanjePrekoTermina(DateTime.UtcNow.AddDays(-50));
        await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes.AddDays(-10)));

        var rezultat = await _controller.GetAll(_krvodajalec.Id);

        Assert.AreEqual(200, Status(rezultat));
        var seznam = Vsebina(rezultat);
        Assert.AreEqual(3, seznam.Count);
        Assert.AreEqual(Danes.AddDays(-10), seznam[0].Datum);
        Assert.IsNotNull(seznam[1].TerminId);
        Assert.AreEqual(_lokacija.Naziv, seznam[1].Lokacija);
        Assert.AreEqual(Danes.AddDays(-200), seznam[2].Datum);
    }

    [TestMethod]
    public async Task Test_GetAll_BrezDarovanj_VrnePrazenSeznam()
    {
        var rezultat = await _controller.GetAll(_krvodajalec.Id);

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual(0, Vsebina(rezultat).Count);
    }

    [TestMethod]
    public async Task Test_GetAll_TujKrvodajalec_VrneForbidden()
    {
        var drug = DodajKrvodajalca(_db, email: "miha@krvko.si", ime: "Miha");

        Assert.AreEqual(403, Status(await _controller.GetAll(drug.Id)));
    }

    [TestMethod]
    public async Task Test_GetAll_NeobstojecKrvodajalec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.GetAll(999)));
    }

    [TestMethod]
    public async Task Test_NaslednjeDarovanje_NedavnoDarovanje_PreostaliCasVeckotNic()
    {
        var datum = Danes.AddDays(-10);
        await _controller.Zapisi(_krvodajalec.Id, Zapis(datum));

        var rezultat = await _controller.NaslednjeDarovanje(_krvodajalec.Id);

        Assert.AreEqual(200, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual(datum, dto.ZadnjeDarovanje);
        Assert.AreEqual(datum.AddMonths(4), dto.NaslednjeMozno);
        Assert.IsFalse(dto.LahkoDaruje);
        Assert.IsTrue(dto.PreostaleSekunde > 0);
        Assert.AreEqual(datum.AddMonths(4).DayNumber - Danes.DayNumber, dto.PreostaliDnevi);
    }

    [TestMethod]
    public async Task Test_NaslednjeDarovanje_MoskiKrvodajalec_RazmikTriMeseci()
    {
        _krvodajalec.Spol = "M";
        _db.SaveChanges();
        var datum = Danes.AddDays(-10);
        await _controller.Zapisi(_krvodajalec.Id, Zapis(datum));

        var dto = Vsebina(await _controller.NaslednjeDarovanje(_krvodajalec.Id));

        Assert.AreEqual(datum.AddMonths(3), dto.NaslednjeMozno);
    }

    [TestMethod]
    public async Task Test_NaslednjeDarovanje_LahkoDarujeTakoj_CasNic()
    {
        var datum = Danes.AddMonths(-6);
        await _controller.Zapisi(_krvodajalec.Id, Zapis(datum));

        var dto = Vsebina(await _controller.NaslednjeDarovanje(_krvodajalec.Id));

        Assert.IsTrue(dto.LahkoDaruje);
        Assert.AreEqual(0, dto.PreostaliDnevi);
        Assert.AreEqual(0L, dto.PreostaleSekunde);
        Assert.AreEqual(datum, dto.ZadnjeDarovanje);
    }

    [TestMethod]
    public async Task Test_NaslednjeDarovanje_BrezDarovanj_LahkoDarujeCasNic()
    {
        var rezultat = await _controller.NaslednjeDarovanje(_krvodajalec.Id);

        Assert.AreEqual(200, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.IsTrue(dto.LahkoDaruje);
        Assert.IsNull(dto.ZadnjeDarovanje);
        Assert.IsNull(dto.NaslednjeMozno);
        Assert.AreEqual(0, dto.PreostaliDnevi);
        Assert.AreEqual(0L, dto.PreostaleSekunde);
    }

    [TestMethod]
    public async Task Test_NaslednjeDarovanje_UpostevaZadnjeDarovanje()
    {
        await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes.AddMonths(-8)));
        await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes.AddDays(-5)));
        await _controller.Zapisi(_krvodajalec.Id, Zapis(Danes.AddMonths(-14)));

        var dto = Vsebina(await _controller.NaslednjeDarovanje(_krvodajalec.Id));

        Assert.AreEqual(Danes.AddDays(-5), dto.ZadnjeDarovanje);
        Assert.IsFalse(dto.LahkoDaruje);
    }

    [TestMethod]
    public async Task Test_NaslednjeDarovanje_DarovanjePrekoTermina_Uposteva()
    {
        var kdaj = DateTime.UtcNow.AddDays(-7);
        DodajDarovanjePrekoTermina(kdaj);

        var dto = Vsebina(await _controller.NaslednjeDarovanje(_krvodajalec.Id));

        Assert.AreEqual(DateOnly.FromDateTime(kdaj), dto.ZadnjeDarovanje);
        Assert.IsFalse(dto.LahkoDaruje);
    }

    [TestMethod]
    public async Task Test_NaslednjeDarovanje_RezervacijaInPreklic_NeStejeta()
    {
        DodajDarovanjePrekoTermina(DateTime.UtcNow.AddDays(-3), StatusiDarovanja.Preklicano);
        DodajDarovanjePrekoTermina(DateTime.UtcNow.AddDays(5), StatusiDarovanja.Rezervirano);

        var dto = Vsebina(await _controller.NaslednjeDarovanje(_krvodajalec.Id));

        Assert.IsTrue(dto.LahkoDaruje);
        Assert.IsNull(dto.ZadnjeDarovanje);
    }

    [TestMethod]
    public async Task Test_NaslednjeDarovanje_TujKrvodajalec_VrneForbidden()
    {
        var drug = DodajKrvodajalca(_db, email: "miha@krvko.si", ime: "Miha");

        Assert.AreEqual(403, Status(await _controller.NaslednjeDarovanje(drug.Id)));
    }

    [TestMethod]
    public async Task Test_NaslednjeDarovanje_NeobstojecKrvodajalec_VrneNotFound()
    {
        Assert.AreEqual(404, Status(await _controller.NaslednjeDarovanje(999)));
    }

    [TestMethod]
    public void Test_DarovanjaController_DovoljenKrvodajalcuInAdminu()
    {
        var vloge = typeof(DarovanjaController).GetCustomAttribute<AuthorizeAttribute>()?.Roles;

        Assert.AreEqual($"{Vloge.Krvodajalec},{Vloge.Admin}", vloge);
    }
}
