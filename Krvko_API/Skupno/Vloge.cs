namespace Krvko_API.Skupno;

// Imena vlog uporabnikov. Zapisana so v žetonu (JWT) ob prijavi
// in jih preverja atribut [Authorize(Roles = Vloge.Admin)].
public static class Vloge
{
    public const string Admin = "admin";
    public const string Zdravnik = "zdravnik";
    public const string Krvodajalec = "krvodajalec";
}
