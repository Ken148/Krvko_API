using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Models;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #1 Registracija in #2 Prijava
[TestClass]
public class AuthControllerTests
{
    private KrvkoDbContext _db = null!;
    private AuthController _controller = null!;

    // Pred VSAKIM testom: nova prazna baza in nov controller
    [TestInitialize]
    public void Priprava()
    {
        _db = UstvariBazo();
        _controller = Pripravi(new AuthController(_db, TestniZeton()));
    }

    [TestCleanup]
    public void Pospravljanje() => _db.Dispose();

    // Prebere polje "vloga" iz žetona (JWT) – tako preverimo, da je vloga pravilno zapisana
    private static string VlogaIzZetona(string zeton)
        => new JsonWebTokenHandler().ReadJsonWebToken(zeton).GetClaim("vloga").Value;

    private static RegistracijaDto VeljavnaRegistracija(string email = "Ana@Krvko.si", string? krvnaSkupina = "0+")
        => new(email, Geslo, " Ana ", " Novak ", "+386 40 123 456", "Z", new DateOnly(1995, 4, 12), krvnaSkupina);

    // ---------- #1 Registracija ----------

    [TestMethod]
    public async Task Test_Registracija_VeljavniPodatki_VrneCreatedInShraniKrvodajalca()
    {
        var rezultat = await _controller.Registracija(VeljavnaRegistracija());

        Assert.AreEqual(201, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual("krvodajalec", dto.Vloga);
        Assert.AreEqual("ana@krvko.si", dto.Email);          // e-pošta poenotena na male črke
        Assert.AreEqual("Ana", dto.Ime);                      // presledki odstranjeni
        Assert.AreEqual("krvodajalec", VlogaIzZetona(dto.Zeton));   // takoj dobi žeton z vlogo

        var krvodajalec = await _db.Krvodajalci.Include(k => k.Uporabnik).SingleAsync();
        Assert.AreEqual("0+", krvodajalec.KrvnaSkupina);
        Assert.IsTrue(krvodajalec.Uporabnik.Aktiven);
        Assert.AreNotEqual(Geslo, krvodajalec.Uporabnik.GesloHash);           // geslo NI shranjeno v čisti obliki
        Assert.IsTrue(Pomocniki.PreveriGeslo(krvodajalec.Uporabnik, Geslo));  // ampak se ga da preveriti
    }

    [TestMethod]
    public async Task Test_Registracija_BrezKrvneSkupine_VrneCreated()
    {
        var rezultat = await _controller.Registracija(VeljavnaRegistracija(krvnaSkupina: null));

        Assert.AreEqual(201, Status(rezultat));
        Assert.IsNull((await _db.Krvodajalci.SingleAsync()).KrvnaSkupina);
    }

    [TestMethod]
    public async Task Test_Registracija_ObstojecaEposta_VrneConflict()
    {
        DodajKrvodajalca(_db, email: "ana@krvko.si");

        var rezultat = await _controller.Registracija(VeljavnaRegistracija("ANA@krvko.si"));

        Assert.AreEqual(409, Status(rezultat));
        Assert.AreEqual(1, await _db.Uporabniki.CountAsync());   // nov uporabnik ni bil dodan
    }

    [TestMethod]
    public async Task Test_Registracija_NeveljavnaKrvnaSkupina_VrneBadRequest()
    {
        var rezultat = await _controller.Registracija(VeljavnaRegistracija(krvnaSkupina: "C+"));

        Assert.AreEqual(400, Status(rezultat));
        Assert.AreEqual(0, await _db.Uporabniki.CountAsync());
    }

    [TestMethod]
    public async Task Test_Registracija_Mladoletnik_VrneBadRequest()
    {
        var mlad = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-17);
        var dto = VeljavnaRegistracija() with { DatumRojstva = mlad };

        var rezultat = await _controller.Registracija(dto);

        Assert.AreEqual(400, Status(rezultat));
        Assert.AreEqual(0, await _db.Uporabniki.CountAsync());
    }

    // ---------- #2 Prijava ----------

    [TestMethod]
    public async Task Test_Prijava_VeljavnePoverilnice_VrneOkInVlogoKrvodajalec()
    {
        var k = DodajKrvodajalca(_db, email: "ana@krvko.si");

        var rezultat = await _controller.Prijava(new PrijavaDto(" Ana@Krvko.si ", Geslo));

        Assert.AreEqual(200, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual("krvodajalec", dto.Vloga);
        Assert.AreEqual(k.Id, dto.KrvodajalecId);
        Assert.IsNull(dto.ZdravnikId);
        Assert.AreEqual("krvodajalec", VlogaIzZetona(dto.Zeton));
    }

    [TestMethod]
    public async Task Test_Prijava_NapacnoGeslo_VrneUnauthorized()
    {
        DodajKrvodajalca(_db, email: "ana@krvko.si");

        var rezultat = await _controller.Prijava(new PrijavaDto("ana@krvko.si", "NapacnoGeslo1"));

        Assert.AreEqual(401, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_Prijava_NeobstojecUporabnik_VrneUnauthorized()
    {
        var rezultat = await _controller.Prijava(new PrijavaDto("ne.obstaja@krvko.si", Geslo));

        Assert.AreEqual(401, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_Prijava_DeaktiviranRacun_VrneForbidden()
    {
        DodajKrvodajalca(_db, email: "ana@krvko.si", aktiven: false);

        var rezultat = await _controller.Prijava(new PrijavaDto("ana@krvko.si", Geslo));

        Assert.AreEqual(403, Status(rezultat));
    }

    [TestMethod]
    public async Task Test_Prijava_Zdravnik_VrneVlogoZdravnik()
    {
        var z = DodajZdravnika(_db, email: "zdravnik@krvko.si");

        var rezultat = await _controller.Prijava(new PrijavaDto("zdravnik@krvko.si", Geslo));

        Assert.AreEqual(200, Status(rezultat));
        var dto = Vsebina(rezultat);
        Assert.AreEqual("zdravnik", dto.Vloga);
        Assert.AreEqual(z.Id, dto.ZdravnikId);
        Assert.AreEqual("zdravnik", VlogaIzZetona(dto.Zeton));
    }

    [TestMethod]
    public async Task Test_Prijava_Admin_VrneVlogoAdmin()
    {
        _db.Admini.Add(new Admin { Ime = "Ad", Priimek = "Min", Uporabnik = NovUporabnik("admin@krvko.si") });
        await _db.SaveChangesAsync();

        var rezultat = await _controller.Prijava(new PrijavaDto("admin@krvko.si", Geslo));

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual("admin", Vsebina(rezultat).Vloga);
        Assert.AreEqual("admin", VlogaIzZetona(Vsebina(rezultat).Zeton));   // admin dobi žeton z vlogo admin
    }

    [TestMethod]
    public async Task Test_Prijava_UporabnikBrezVloge_VrneBrezVloge()
    {
        _db.Uporabniki.Add(NovUporabnik("nihce@krvko.si"));
        await _db.SaveChangesAsync();

        var rezultat = await _controller.Prijava(new PrijavaDto("nihce@krvko.si", Geslo));

        Assert.AreEqual(200, Status(rezultat));
        Assert.AreEqual("brez vloge", Vsebina(rezultat).Vloga);
    }
}
