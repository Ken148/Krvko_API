using System.Reflection;
using Krvko_API.Controllers;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;

namespace Krvko_API.test.Controllers;

// Preveri, da imajo nove metode (#11–#15) pravilne atribute [Authorize(Roles = ...)].
// Dejansko zavrnitev (401/403) preverijo Postman testi, ki kličejo pravi API.
[TestClass]
public class Avtorizacija11do15Tests
{
    private static string? VlogeNaMetodi(Type controller, string metoda)
        => controller.GetMethod(metoda)!.GetCustomAttribute<AuthorizeAttribute>()?.Roles;

    [TestMethod]
    [DataRow(typeof(LokacijeController), nameof(LokacijeController.SpremeniStatus))]
    [DataRow(typeof(ZdravnikLokacijeController), nameof(ZdravnikLokacijeController.Nastavi))]
    public void Test_AdminMetode_ZahtevajoVlogoAdmin(Type controller, string metoda)
    {
        Assert.AreEqual(Vloge.Admin, VlogeNaMetodi(controller, metoda));
    }

    [TestMethod]
    [DataRow(nameof(TerminiController.Moji))]
    [DataRow(nameof(TerminiController.DodajUrnik))]
    [DataRow(nameof(TerminiController.Uredi))]
    [DataRow(nameof(TerminiController.Izbrisi))]
    public void Test_UrnikiMetode_ZahtevajoVlogoZdravnik(string metoda)
    {
        Assert.AreEqual(Vloge.Zdravnik, VlogeNaMetodi(typeof(TerminiController), metoda));
    }

    [TestMethod]
    public void Test_PregledLokacijZdravnika_DovoljenAdminuInZdravniku()
    {
        Assert.AreEqual("admin,zdravnik", VlogeNaMetodi(typeof(ZdravnikLokacijeController), nameof(ZdravnikLokacijeController.GetAll)));
    }

    [TestMethod]
    [DataRow(typeof(LokacijeController), nameof(LokacijeController.Mesta))]
    [DataRow(typeof(LokacijeController), nameof(LokacijeController.Regije))]
    [DataRow(typeof(LokacijeController), nameof(LokacijeController.ProstiTermini))]
    [DataRow(typeof(KrvodajalciController), nameof(KrvodajalciController.IzberiLokacijo))]
    [DataRow(typeof(KrvodajalciController), nameof(KrvodajalciController.GetIzbranoLokacijo))]
    [DataRow(typeof(KrvodajalciController), nameof(KrvodajalciController.PreveriPogoje))]
    public void Test_JavneMetode_StaDostopniBrezVloge(Type controller, string metoda)
    {
        Assert.IsNull(controller.GetMethod(metoda)!.GetCustomAttribute<AuthorizeAttribute>());
    }
}