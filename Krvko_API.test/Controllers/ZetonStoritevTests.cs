using Krvko_API.Skupno;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Testi za ustvarjanje žetonov (JWT)
[TestClass]
public class ZetonStoritevTests
{
    [TestMethod]
    public void Test_Ustvari_ZetonVsebujeIdEpostoInVlogo()
    {
        var zeton = TestniZeton().Ustvari(42, "ana@krvko.si", Vloge.Krvodajalec);

        var prebran = new JsonWebTokenHandler().ReadJsonWebToken(zeton);
        Assert.AreEqual("42", prebran.GetClaim(ZetonPolja.UporabnikId).Value);
        Assert.AreEqual("ana@krvko.si", prebran.GetClaim(ZetonPolja.Email).Value);
        Assert.AreEqual("krvodajalec", prebran.GetClaim(ZetonPolja.Vloga).Value);
        Assert.IsTrue(prebran.ValidTo > DateTime.UtcNow);   // žeton še ni potekel
    }

    [TestMethod]
    public async Task Test_Ustvari_PodpisVeljaSPravimKljucem()
    {
        var zeton = TestniZeton().Ustvari(1, "ana@krvko.si", Vloge.Admin);

        var rezultat = await new JsonWebTokenHandler().ValidateTokenAsync(zeton, new TokenValidationParameters
        {
            ValidIssuer = "Krvko",
            ValidAudience = "Krvko",
            IssuerSigningKey = TestneJwtNastavitve.PodpisniKljuc()
        });

        Assert.IsTrue(rezultat.IsValid);
    }

    [TestMethod]
    public async Task Test_Ustvari_PodpisNeVeljaZDrugimKljucem()
    {
        // Ponarejevalec, ki ne pozna našega ključa, ne more narediti veljavnega žetona
        var zeton = TestniZeton().Ustvari(1, "ana@krvko.si", Vloge.Admin);
        var drugKljuc = new JwtNastavitve { Kljuc = "cisto-drug-kljuc-ki-ga-api-ne-pozna-0987654321" };

        var rezultat = await new JsonWebTokenHandler().ValidateTokenAsync(zeton, new TokenValidationParameters
        {
            ValidIssuer = "Krvko",
            ValidAudience = "Krvko",
            IssuerSigningKey = drugKljuc.PodpisniKljuc()
        });

        Assert.IsFalse(rezultat.IsValid);
    }
}
