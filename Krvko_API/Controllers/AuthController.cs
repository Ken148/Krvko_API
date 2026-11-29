using Krvko_API.Data;
using Krvko_API.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Controllers;

// Funkcionalnosti #1 Registracija in #2 Prijava
[ApiController]          // vklopi samodejno preverjanje DTO-jev (400, če podatki niso pravilni)
[Route("api/auth")]      // vsi endpointi tu se začnejo z /api/auth
public class AuthController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    // PasswordHasher je vgrajen v ASP.NET (ni treba nameščati paketa).
    // Gesla NIKOLI ne shranjujemo v čisti obliki – shranimo samo "hash"
    // (enosmerno zakodirano obliko, iz katere gesla ni mogoče dobiti nazaj).
    private static readonly PasswordHasher<Uporabnik> _hasher = new();

    // Dependency injection: ASP.NET sam poda DbContext (registriran v Program.cs)
    public AuthController(KrvkoDbContext db)
    {
        _db = db;
    }

    // #1 Registracija krvodajalca
    // POST /api/auth/registracija
    [HttpPost("registracija")]
    public async Task<ActionResult<PrijavljenUporabnikDto>> Registracija(RegistracijaDto dto)
    {
        // E-pošto poenotimo (brez presledkov, male črke), da "Ana@x.si" in "ana@x.si" štejeta kot isti
        var email = dto.Email.Trim().ToLowerInvariant();

        // Ali uporabnik s tem e-naslovom že obstaja?
        if (await _db.Uporabniki.AnyAsync(u => u.Email == email))
            return Conflict("Uporabnik s tem e-poštnim naslovom že obstaja.");   // 409

        var uporabnik = new Uporabnik
        {
            Email = email,
            UstvarjenOb = DateTime.UtcNow
        };
        uporabnik.GesloHash = _hasher.HashPassword(uporabnik, dto.Geslo);

        var krvodajalec = new Krvodajalec
        {
            Ime = dto.Ime.Trim(),
            Priimek = dto.Priimek.Trim(),
            Telefon = dto.Telefon.Trim(),
            KrvnaSkupina = dto.KrvnaSkupina,
            Uporabnik = uporabnik      // povežemo prek navigacije – EF sam nastavi UporabnikId
        };

        // Dodamo oba zapisa in shranimo z ENIM SaveChanges.
        // EF to izvede v eni transakciji: ali se shranita oba ali nobeden.
        _db.Krvodajalci.Add(krvodajalec);
        await _db.SaveChangesAsync();

        var rezultat = new PrijavljenUporabnikDto(
            uporabnik.Id, uporabnik.Email, "krvodajalec",
            krvodajalec.Id, krvodajalec.Ime, krvodajalec.Priimek);

        // 201 Created + glava Location, ki kaže na podatke novega krvodajalca
        return CreatedAtAction(
            nameof(KrvodajalciController.GetById),
            "Krvodajalci",
            new { id = krvodajalec.Id },
            rezultat);
    }

    // #2 Prijava
    // POST /api/auth/prijava
    [HttpPost("prijava")]
    public async Task<ActionResult<PrijavljenUporabnikDto>> Prijava(PrijavaDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        // Include = naloži tudi povezane vloge (JOIN), da vemo, kdo je uporabnik
        var uporabnik = await _db.Uporabniki
            .Include(u => u.Krvodajalec)
            .Include(u => u.Zdravnik)
            .Include(u => u.Admin)
            .FirstOrDefaultAsync(u => u.Email == email);

        // Namenoma enako sporočilo za "ni uporabnika" in "napačno geslo" –
        // tako napadalec ne more ugotoviti, kateri e-naslovi so registrirani.
        if (uporabnik == null)
            return Unauthorized("Napačna e-pošta ali geslo.");   // 401

        var preverjanje = _hasher.VerifyHashedPassword(uporabnik, uporabnik.GesloHash, dto.Geslo);
        if (preverjanje == PasswordVerificationResult.Failed)
            return Unauthorized("Napačna e-pošta ali geslo.");   // 401

        // Določimo vlogo uporabnika
        PrijavljenUporabnikDto rezultat;
        if (uporabnik.Krvodajalec != null)
            rezultat = new(uporabnik.Id, uporabnik.Email, "krvodajalec",
                uporabnik.Krvodajalec.Id, uporabnik.Krvodajalec.Ime, uporabnik.Krvodajalec.Priimek);
        else if (uporabnik.Zdravnik != null)
            rezultat = new(uporabnik.Id, uporabnik.Email, "zdravnik",
                null, uporabnik.Zdravnik.Ime, uporabnik.Zdravnik.Priimek);
        else if (uporabnik.Admin != null)
            rezultat = new(uporabnik.Id, uporabnik.Email, "admin",
                null, uporabnik.Admin.Ime, uporabnik.Admin.Priimek);
        else
            rezultat = new(uporabnik.Id, uporabnik.Email, "brez vloge", null, null, null);

        return Ok(rezultat);   // 200
    }
}
