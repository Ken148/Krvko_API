using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Krvko_API.Skupno;

// Nastavitve za žetone (JWT). Preberejo se iz razdelka "Jwt" v konfiguraciji:
//  - Izdajatelj, Obcinstvo, TrajanjeUr: v appsettings.json (niso skrivnost)
//  - Kljuc: SKRIVNOST – lokalno v appsettings.Development.json, v Azure kot nastavitev Jwt__Kljuc
public class JwtNastavitve
{
    public string Kljuc { get; set; } = string.Empty;
    public string Izdajatelj { get; set; } = "Krvko";
    public string Obcinstvo { get; set; } = "Krvko";
    public int TrajanjeUr { get; set; } = 8;

    // Ključ za podpis žetona, narejen iz besedila v nastavitvah
    public SymmetricSecurityKey PodpisniKljuc() => new(Encoding.UTF8.GetBytes(Kljuc));
}

// Imena podatkov (claims), ki jih zapišemo v žeton
public static class ZetonPolja
{
    public const string UporabnikId = "sub";
    public const string Email = "email";
    public const string Vloga = "vloga";
}

// Ustvari žeton (JWT) ob prijavi.
// Žeton je kot "izkaznica": vsebuje id uporabnika, e-pošto in vlogo ter je podpisan s skrivnim ključem.
// Odjemalec (Postman, app) ga pošilja v glavi "Authorization: Bearer <žeton>".
// API podpis preveri – če je kdo žeton spremenil (npr. vlogo v "admin"), podpis ne velja več.
public class ZetonStoritev
{
    private readonly JwtNastavitve _nastavitve;

    public ZetonStoritev(JwtNastavitve nastavitve)
    {
        _nastavitve = nastavitve;
    }

    public string Ustvari(int uporabnikId, string email, string vloga)
    {
        var opis = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ZetonPolja.UporabnikId, uporabnikId.ToString()),
                new Claim(ZetonPolja.Email, email),
                new Claim(ZetonPolja.Vloga, vloga)
            }),
            Issuer = _nastavitve.Izdajatelj,
            Audience = _nastavitve.Obcinstvo,
            Expires = DateTime.UtcNow.AddHours(_nastavitve.TrajanjeUr),
            SigningCredentials = new SigningCredentials(_nastavitve.PodpisniKljuc(), SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(opis);
    }
}
