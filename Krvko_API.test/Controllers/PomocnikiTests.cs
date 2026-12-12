using Krvko_API.Skupno;
using Models;

namespace Krvko_API.test.Controllers;

// Enotski testi za pomožne funkcije (gesla, e-pošta, starost)
[TestClass]
public class PomocnikiTests
{
    [TestMethod]
    public void Test_ZakodirajGeslo_InPreveriGeslo_PravilnoInNapacnoGeslo()
    {
        var u = new Uporabnik { Email = "ana@krvko.si" };
        u.GesloHash = Pomocniki.ZakodirajGeslo(u, "Geslo123");

        Assert.AreNotEqual("Geslo123", u.GesloHash);
        Assert.IsTrue(Pomocniki.PreveriGeslo(u, "Geslo123"));
        Assert.IsFalse(Pomocniki.PreveriGeslo(u, "geslo123"));
    }

    [TestMethod]
    public void Test_NormalizirajEmail_OdstraniPresledkeInPretvoriVMaleCrke()
    {
        Assert.AreEqual("ana@krvko.si", Pomocniki.NormalizirajEmail("  Ana@KRVKO.si "));
    }

    [TestMethod]
    public void Test_IzracunajStarost_RojstniDanZeBil()
    {
        var danes = DateOnly.FromDateTime(DateTime.UtcNow);

        Assert.AreEqual(20, Pomocniki.IzracunajStarost(danes.AddYears(-20)));
    }

    [TestMethod]
    public void Test_IzracunajStarost_RojstniDanSeNiBil()
    {
        var danes = DateOnly.FromDateTime(DateTime.UtcNow);

        Assert.AreEqual(19, Pomocniki.IzracunajStarost(danes.AddYears(-20).AddDays(1)));
    }
}
