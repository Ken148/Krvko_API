using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Controllers;

// Funkcionalnosti #1 Registracija in #2 Prijava
// Ta dva endpointa sta dostopna brez prijave – tukaj uporabnik žeton šele DOBI.
[ApiController]          // vklopi samodejno preverjanje DTO-jev (400, če podatki niso pravilni)
[Route("api/auth")]      // vsi endpointi tu se začnejo z /api/auth
public class AuthController : ControllerBase
{
    private readonly KrvkoDbContext _db;
    private readonly ZetonStoritev _zeton;

    // Dependency injection: ASP.NET sam poda DbContext in storitev za žetone (registrirana v Program.cs)
    public AuthController(KrvkoDbContext db, ZetonStoritev zeton)
    {
        _db = db;
        _zeton = zeton;
    }

    // #1 Registracija krvodajalca
    // POST /api/auth/registracija
    // Pogoji zadovoljstva: veljavni podatki → 201, obstoječa e-pošta → 409,
    //                      šibko geslo → 400, prazna obvezna polja → 400
    [HttpPost("registracija")]
    public async Task<ActionResult<PrijavljenUporabnikDto>> Registracija(RegistracijaDto dto)
    {
        // Preverjanja, ki jih atributi v DTO-ju ne znajo narediti:
        if (dto.KrvnaSkupina != null && !KrvneSkupine.Vse.Contains(dto.KrvnaSkupina))
            ModelState.AddModelError(nameof(dto.KrvnaSkupina), Pravila.KrvnaSkupinaNapaka);

        if (Pomocniki.IzracunajStarost(dto.DatumRojstva!.Value) < Pravila.MinStarost)
            ModelState.AddModelError(nameof(dto.DatumRojstva), $"Krvodajalec mora biti star vsaj {Pravila.MinStarost} let.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);   // 400 v enaki obliki kot samodejne napake

        var email = Pomocniki.NormalizirajEmail(dto.Email);

        // Ali uporabnik s tem e-naslovom že obstaja?
        if (await _db.Uporabniki.AnyAsync(u => u.Email == email))
            return Conflict("Uporabnik s tem e-poštnim naslovom že obstaja.");   // 409

        var uporabnik = new Uporabnik
        {
            Email = email,
            UstvarjenOb = DateTime.UtcNow,
            Aktiven = true
        };
        uporabnik.GesloHash = Pomocniki.ZakodirajGeslo(uporabnik, dto.Geslo);

        var krvodajalec = new Krvodajalec
        {
            Ime = dto.Ime.Trim(),
            Priimek = dto.Priimek.Trim(),
            Telefon = dto.Telefon.Trim(),
            Spol = dto.Spol,
            DatumRojstva = dto.DatumRojstva!.Value,
            KrvnaSkupina = dto.KrvnaSkupina,
            Uporabnik = uporabnik      // povežemo prek navigacije – EF sam nastavi UporabnikId
        };

        // Dodamo oba zapisa in shranimo z ENIM SaveChanges.
        // EF to izvede v eni transakciji: ali se shranita oba ali nobeden.
        _db.Krvodajalci.Add(krvodajalec);
        await _db.SaveChangesAsync();

        // Po registraciji je krvodajalec takoj prijavljen – dobi žeton
        var rezultat = new PrijavljenUporabnikDto(
            uporabnik.Id, uporabnik.Email, Vloge.Krvodajalec,
            krvodajalec.Id, null, krvodajalec.Ime, krvodajalec.Priimek,
            _zeton.Ustvari(uporabnik.Id, uporabnik.Email, Vloge.Krvodajalec));

        // 201 Created + glava Location, ki kaže na podatke novega krvodajalca
        return CreatedAtAction(
            nameof(KrvodajalciController.GetById), "Krvodajalci",
            new { id = krvodajalec.Id }, rezultat);
    }

    // #2 Prijava
    // POST /api/auth/prijava
    // Pogoji zadovoljstva: veljavne poverilnice → 200, napačno geslo → 401,
    //                      neobstoječ uporabnik → 401, deaktiviran račun → 403
    [HttpPost("prijava")]
    public async Task<ActionResult<PrijavljenUporabnikDto>> Prijava(PrijavaDto dto)
    {
        var email = Pomocniki.NormalizirajEmail(dto.Email);

        // Include = naloži tudi povezane vloge (JOIN), da vemo, kdo je uporabnik
        var uporabnik = await _db.Uporabniki
            .Include(u => u.Krvodajalec)
            .Include(u => u.Zdravnik)
            .Include(u => u.Admin)
            .FirstOrDefaultAsync(u => u.Email == email);

        // Namenoma enako sporočilo za "ni uporabnika" in "napačno geslo" –
        // tako napadalec ne more ugotoviti, kateri e-naslovi so registrirani.
        if (uporabnik == null || !Pomocniki.PreveriGeslo(uporabnik, dto.Geslo))
            return Unauthorized("Napačna e-pošta ali geslo.");   // 401

        // Geslo je pravilno, ampak račun je deaktiviral administrator
        if (!uporabnik.Aktiven)
            return StatusCode(StatusCodes.Status403Forbidden, "Račun je deaktiviran.");   // 403

        // Določimo vlogo uporabnika in ustvarimo žeton, v katerem je ta vloga zapisana
        string vloga;
        int? krvodajalecId = null, zdravnikId = null;
        string? ime = null, priimek = null;

        if (uporabnik.Krvodajalec != null)
        {
            vloga = Vloge.Krvodajalec;
            krvodajalecId = uporabnik.Krvodajalec.Id;
            ime = uporabnik.Krvodajalec.Ime;
            priimek = uporabnik.Krvodajalec.Priimek;
        }
        else if (uporabnik.Zdravnik != null)
        {
            vloga = Vloge.Zdravnik;
            zdravnikId = uporabnik.Zdravnik.Id;
            ime = uporabnik.Zdravnik.Ime;
            priimek = uporabnik.Zdravnik.Priimek;
        }
        else if (uporabnik.Admin != null)
        {
            vloga = Vloge.Admin;
            ime = uporabnik.Admin.Ime;
            priimek = uporabnik.Admin.Priimek;
        }
        else
        {
            vloga = "brez vloge";
        }

        var rezultat = new PrijavljenUporabnikDto(
            uporabnik.Id, uporabnik.Email, vloga, krvodajalecId, zdravnikId, ime, priimek,
            _zeton.Ustvari(uporabnik.Id, uporabnik.Email, vloga));

        return Ok(rezultat);   // 200
    }
}
