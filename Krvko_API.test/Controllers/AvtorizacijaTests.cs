using System.Reflection;
using Krvko_API.Controllers;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;

namespace Krvko_API.test.Controllers;

// Pogoja #6 in #8: "Preveri s klicem brez vloge admina (zavrnitev)".
// Enotski test controllerja ne gre skozi preverjanje prijave (to dela ASP.NET pred controllerjem),
// zato tukaj preverimo, da imajo admin metode atribut [Authorize(Roles = "admin")].
// Dejansko zavrnitev (401/403) preverijo Postman testi, ki kličejo pravi API.
[TestClass]
public class AvtorizacijaTests
{
    private static string? VlogeNaMetodi(Type controller, string metoda)
        => controller.GetMethod(metoda)!.GetCustomAttribute<AuthorizeAttribute>()?.Roles;

    [TestMethod]
    [DataRow(typeof(ZdravnikiController), nameof(ZdravnikiController.Ustvari))]
    [DataRow(typeof(ZdravnikiController), nameof(ZdravnikiController.Uredi))]
    [DataRow(typeof(ZdravnikiController), nameof(ZdravnikiController.Izbrisi))]
    [DataRow(typeof(KrvodajalciController), nameof(KrvodajalciController.GetAll))]
    [DataRow(typeof(KrvodajalciController), nameof(KrvodajalciController.Uredi))]
    [DataRow(typeof(KrvodajalciController), nameof(KrvodajalciController.SpremeniStatus))]
    [DataRow(typeof(LokacijeController), nameof(LokacijeController.Ustvari))]
    [DataRow(typeof(LokacijeController), nameof(LokacijeController.Uredi))]
    [DataRow(typeof(LokacijeController), nameof(LokacijeController.Izbrisi))]
    public void Test_AdminMetode_ZahtevajoVlogoAdmin(Type controller, string metoda)
    {
        Assert.AreEqual(Vloge.Admin, VlogeNaMetodi(controller, metoda));
    }

    [TestMethod]
    [DataRow(nameof(AuthController.Registracija))]
    [DataRow(nameof(AuthController.Prijava))]
    public void Test_RegistracijaInPrijava_StaDostopniBrezPrijave(string metoda)
    {
        Assert.IsNull(typeof(AuthController).GetMethod(metoda)!.GetCustomAttribute<AuthorizeAttribute>());
    }
}
