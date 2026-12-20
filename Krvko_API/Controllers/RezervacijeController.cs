using System.Security.Claims;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Controllers;

// Funkcionalnosti #18 Odjava termina (krvodajalec), #19 Potrditev termina krvodajalca
// in #20 Pregled in vnos zdravstvenega pregleda (zdravnik)
[ApiController]
[Route("api/rezervacije")]
public class RezervacijeController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    public RezervacijeController(KrvkoDbContext db)
    {
        _db = db;
    }

    // DELETE /api/rezervacije/5     (id dobiš ob rezervaciji: "darovanjeId")
    // lastna rezervacija → 204 (termin postane prost), tuja → 403,
    // že odjavljena → 409, neobstoječa → 404
    [Authorize(Roles = Vloge.Krvodajalec)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Odjavi(int id)
    {
        // Krvodajalca določimo iz žetona, da nihče ne more odjaviti tujega termina
        var vrednost = User.FindFirstValue("sub");
        if (!int.TryParse(vrednost, out var uporabnikId))
            return StatusCode(StatusCodes.Status403Forbidden, "Krvodajalec ni najden.");

        var krvodajalec = await _db.Krvodajalci.FirstOrDefaultAsync(k => k.UporabnikId == uporabnikId);
        if (krvodajalec == null)
            return StatusCode(StatusCodes.Status403Forbidden, "Krvodajalec ni najden.");

        var darovanje = await _db.Darovanja
            .Include(d => d.Termin)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (darovanje == null)
            return NotFound("Rezervacija ne obstaja.");   // 404

        if (darovanje.KrvodajalecId != krvodajalec.Id)
            return StatusCode(StatusCodes.Status403Forbidden, "Tuje rezervacije ne morete odjaviti.");   // 403

        if (darovanje.Status == StatusiDarovanja.Preklicano)
            return Conflict("Rezervacija je že odjavljena.");   // 409

        if (darovanje.Status == StatusiDarovanja.Opravljeno)
            return Conflict("Darovanje je že opravljeno, odjava ni mogoča.");   // 409

        if (darovanje.Termin.DatumCasDogodka <= DateTime.UtcNow)
            return Conflict("Termin je že potekel, odjava ni več mogoča.");   // 409

        // Zapisa ne brišemo, ampak ga označimo kot preklicanega (ostane zgodovina),
        // mesto pa vrnemo v termin.
        darovanje.Status = StatusiDarovanja.Preklicano;
        darovanje.Termin.ProstaMesta++;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Nekdo je medtem spremenil termin (npr. dvojni klik na "Odjavi")
            return Conflict("Termin se je medtem spremenil, poskusite znova.");
        }

        return NoContent();   // 204
    }

    // #19 Potrditev termina krvodajalca (zdravnik)
    // POST /api/rezervacije/5/potrditev
    // nepotrjena → 200 (potrjena), že potrjena → 409, rezervacija na tujem terminu → 403
    [Authorize(Roles = Vloge.Zdravnik)]
    [HttpPost("{id:int}/potrditev")]
    public async Task<ActionResult<RezervacijaPregledDto>> Potrdi(int id)
    {
        var vrednost = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!int.TryParse(vrednost, out var uporabnikId))
            return StatusCode(StatusCodes.Status403Forbidden, "Zdravnik ni najden.");

        var zdravnik = await _db.Zdravniki.FirstOrDefaultAsync(z => z.UporabnikId == uporabnikId);
        if (zdravnik == null)
            return StatusCode(StatusCodes.Status403Forbidden, "Zdravnik ni najden.");

        var darovanje = await _db.Darovanja
            .Include(d => d.Termin)
            .Include(d => d.Krvodajalec)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (darovanje == null)
            return NotFound("Rezervacija ne obstaja.");   // 404

        // Potrdi lahko samo zdravnik, ki vodi ta termin
        if (darovanje.Termin.ZdravnikId != zdravnik.Id)
            return StatusCode(StatusCodes.Status403Forbidden, "Tuje rezervacije ne morete potrditi.");   // 403

        if (darovanje.Status != StatusiDarovanja.Rezervirano)
            return Conflict("Rezervacija je odjavljena ali darovanje že opravljeno.");   // 409

        if (darovanje.PotrjenoOb != null)
            return Conflict("Rezervacija je že potrjena.");   // 409

        if (darovanje.Termin.DatumCasDogodka <= DateTime.UtcNow)
            return Conflict("Termin je že potekel.");   // 409

        darovanje.PotrjenoOb = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var k = darovanje.Krvodajalec;
        return Ok(new RezervacijaPregledDto(darovanje.Id, k.Id, k.Ime, k.Priimek, k.KrvnaSkupina,
            darovanje.Status, true, darovanje.PotrjenoOb));   // 200
    }

    // ---------- #20 Pregled in vnos zdravstvenega pregleda (zdravnik) ----------

    // Najde rezervacijo in preveri, da jo sme obravnavati prijavljeni zdravnik (vodi njen termin).
    private async Task<(Darovanje? darovanje, Zdravnik? zdravnik, ActionResult? napaka)> NaloziZaZdravnika(int id)
    {
        var vrednost = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!int.TryParse(vrednost, out var uporabnikId))
            return (null, null, StatusCode(StatusCodes.Status403Forbidden, "Zdravnik ni najden."));

        var zdravnik = await _db.Zdravniki.FirstOrDefaultAsync(z => z.UporabnikId == uporabnikId);
        if (zdravnik == null)
            return (null, null, StatusCode(StatusCodes.Status403Forbidden, "Zdravnik ni najden."));

        var darovanje = await _db.Darovanja
            .Include(d => d.Termin)
            .Include(d => d.ZdravstveniPregled)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (darovanje == null)
            return (null, zdravnik, NotFound("Rezervacija ne obstaja."));   // 404

        if (darovanje.Termin.ZdravnikId != zdravnik.Id)
            return (null, zdravnik, StatusCode(StatusCodes.Status403Forbidden, "Te rezervacije ne obravnavate."));   // 403

        return (darovanje, zdravnik, null);
    }

    private static ZdravstveniPregledDto VDto(ZdravstveniPregled p, int krvodajalecId) =>
        new(p.Id, p.DarovanjeId, krvodajalecId, p.ZdravnikId, p.Hemoglobin, p.KrvniTlak,
            p.TezaKg, p.Primeren, p.Opombe, p.IzvedenOb);

    // POST /api/rezervacije/5/pregled
    // primeren → 201, neprimeren + razlog → 201, neprimeren brez razloga → 400,
    // brez (veljavne) rezervacije → 404 / 409, pregled že vnesen → 409
    [Authorize(Roles = Vloge.Zdravnik)]
    [HttpPost("{id:int}/pregled")]
    public async Task<ActionResult<ZdravstveniPregledDto>> VnesiPregled(int id, ZdravstveniPregledVnosDto dto)
    {
        var (darovanje, zdravnik, napaka) = await NaloziZaZdravnika(id);
        if (napaka != null)
            return napaka;

        if (darovanje!.Status != StatusiDarovanja.Rezervirano)
            return Conflict("Krvodajalec nima veljavne rezervacije (odjavljena ali že opravljena).");   // 409

        if (darovanje.ZdravstveniPregled != null)
            return Conflict("Pregled je za to rezervacijo že vnesen.");   // 409

        if (dto.Primeren == false && string.IsNullOrWhiteSpace(dto.Opombe))
        {
            ModelState.AddModelError(nameof(dto.Opombe), "Pri rezultatu \"neprimeren\" je razlog obvezen.");
            return ValidationProblem(ModelState);   // 400
        }

        var pregled = new ZdravstveniPregled
        {
            DarovanjeId = darovanje.Id,
            ZdravnikId = zdravnik!.Id,
            Hemoglobin = dto.Hemoglobin,
            KrvniTlak = dto.KrvniTlak,
            TezaKg = dto.TezaKg,
            Primeren = dto.Primeren!.Value,
            Opombe = string.IsNullOrWhiteSpace(dto.Opombe) ? null : dto.Opombe.Trim(),
            IzvedenOb = DateTime.UtcNow
        };
        _db.ZdravstveniPregledi.Add(pregled);
        await _db.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, VDto(pregled, darovanje.KrvodajalecId));
    }

    // GET /api/rezervacije/5/pregled   → shranjeni pregled (200) ali 404, če ga še ni
    [Authorize(Roles = Vloge.Zdravnik)]
    [HttpGet("{id:int}/pregled")]
    public async Task<ActionResult<ZdravstveniPregledDto>> Pregled(int id)
    {
        var (darovanje, _, napaka) = await NaloziZaZdravnika(id);
        if (napaka != null)
            return napaka;

        if (darovanje!.ZdravstveniPregled == null)
            return NotFound("Pregled za to rezervacijo še ni vnesen.");

        return Ok(VDto(darovanje.ZdravstveniPregled, darovanje.KrvodajalecId));
    }
}