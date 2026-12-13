using Krvko_API.Data;
using Krvko_API.Skupno;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Testi za samodejno ustvarjanje začetnega administratorja ob zagonu
[TestClass]
public class ZacetniPodatkiTests
{
    private static IConfiguration Konfiguracija(string? email, string? geslo)
        => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Admin:Email"] = email,
                ["Admin:Geslo"] = geslo
            })
            .Build();

    [TestMethod]
    public async Task Test_UstvariAdminaCeNeObstaja_PraznaBaza_UstvariAdmina()
    {
        using var db = UstvariBazo();

        await ZacetniPodatki.UstvariAdminaCeNeObstajaAsync(db, Konfiguracija(" Admin@Krvko.si ", "Admin123"), NullLogger.Instance);

        var admin = await db.Admini.Include(a => a.Uporabnik).SingleAsync();
        Assert.AreEqual("admin@krvko.si", admin.Uporabnik.Email);
        Assert.IsTrue(Pomocniki.PreveriGeslo(admin.Uporabnik, "Admin123"));
    }

    [TestMethod]
    public async Task Test_UstvariAdminaCeNeObstaja_AdminZeObstaja_NePodvoji()
    {
        using var db = UstvariBazo();
        var konfiguracija = Konfiguracija("admin@krvko.si", "Admin123");

        await ZacetniPodatki.UstvariAdminaCeNeObstajaAsync(db, konfiguracija, NullLogger.Instance);
        await ZacetniPodatki.UstvariAdminaCeNeObstajaAsync(db, konfiguracija, NullLogger.Instance);

        Assert.AreEqual(1, await db.Admini.CountAsync());
    }

    [TestMethod]
    public async Task Test_UstvariAdminaCeNeObstaja_BrezNastavitev_NeUstvariNicesar()
    {
        using var db = UstvariBazo();

        await ZacetniPodatki.UstvariAdminaCeNeObstajaAsync(db, Konfiguracija(null, null), NullLogger.Instance);

        Assert.AreEqual(0, await db.Uporabniki.CountAsync());
    }
}
