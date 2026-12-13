using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Controllers;

// Funkcionalnosti #6 Dodajanje zdravnika in #7 Urejanje zdravnika
// Pregled zdravnikov je javen, dodajanje/urejanje/brisanje pa samo za administratorja.
[ApiController]
[Route("api/zdravniki")]
public class ZdravnikiController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    public ZdravnikiController(KrvkoDbContext db)
    {
        _db = db;
    }

    // Seznam vseh zdravnikov
    // GET /api/zdravniki
    [HttpGet]
    public async Task<ActionResult<List<ZdravnikDto>>> GetAll()
    {
        var seznam = await _db.Zdravniki
            .OrderBy(z => z.Priimek).ThenBy(z => z.Ime)
            .Select(z => new ZdravnikDto(z.Id, z.UporabnikId, z.Uporabnik.Email, z.Ime, z.Priimek, z.StLicence))
            .ToListAsync();

        return Ok(seznam);
    }

    // En zdravnik
    // GET /api/zdravniki/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ZdravnikDto>> GetById(int id)
    {
        var zdravnik = await _db.Zdravniki
            .Where(z => z.Id == id)
            .Select(z => new ZdravnikDto(z.Id, z.UporabnikId, z.Uporabnik.Email, z.Ime, z.Priimek, z.StLicence))
            .FirstOrDefaultAsync();

        if (zdravnik == null)
            return NotFound("Zdravnik ne obstaja.");   // 404

        return Ok(zdravnik);
    }

    // #6 Dodajanje zdravnika
    // POST /api/zdravniki
    // Ustvari uporabniški račun (za prijavo) + zapis zdravnika – v eni transakciji
    [Authorize(Roles = Vloge.Admin)]   // samo administrator (brez žetona → 401, druga vloga → 403)
    [HttpPost]
    public async Task<ActionResult<ZdravnikDto>> Ustvari(ZdravnikUstvariDto dto)
    {
        var email = Pomocniki.NormalizirajEmail(dto.Email);
        var licenca = dto.StLicence.Trim();

        if (await _db.Uporabniki.AnyAsync(u => u.Email == email))
            return Conflict("Uporabnik s tem e-poštnim naslovom že obstaja.");   // 409

        if (await _db.Zdravniki.AnyAsync(z => z.StLicence == licenca))
            return Conflict("Zdravnik s to številko licence že obstaja.");   // 409

        var uporabnik = new Uporabnik
        {
            Email = email,
            UstvarjenOb = DateTime.UtcNow,
            Aktiven = true
        };
        uporabnik.GesloHash = Pomocniki.ZakodirajGeslo(uporabnik, dto.Geslo);

        var zdravnik = new Zdravnik
        {
            Ime = dto.Ime.Trim(),
            Priimek = dto.Priimek.Trim(),
            StLicence = licenca,
            Uporabnik = uporabnik
        };

        _db.Zdravniki.Add(zdravnik);
        await _db.SaveChangesAsync();

        var rezultat = new ZdravnikDto(zdravnik.Id, uporabnik.Id, uporabnik.Email,
            zdravnik.Ime, zdravnik.Priimek, zdravnik.StLicence);

        return CreatedAtAction(nameof(GetById), new { id = zdravnik.Id }, rezultat);   // 201
    }

    // #7 Urejanje zdravnika
    // PUT /api/zdravniki/5
    [Authorize(Roles = Vloge.Admin)]   // samo administrator (brez žetona → 401, druga vloga → 403)
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Uredi(int id, ZdravnikUrediDto dto)
    {
        // Include: rabimo tudi Uporabnika, ker je e-pošta shranjena na njem
        var zdravnik = await _db.Zdravniki
            .Include(z => z.Uporabnik)
            .FirstOrDefaultAsync(z => z.Id == id);

        if (zdravnik == null)
            return NotFound("Zdravnik ne obstaja.");   // 404

        var email = Pomocniki.NormalizirajEmail(dto.Email);
        var licenca = dto.StLicence.Trim();

        // Nova e-pošta ne sme pripadati drugemu uporabniku
        if (await _db.Uporabniki.AnyAsync(u => u.Email == email && u.Id != zdravnik.UporabnikId))
            return Conflict("Ta e-poštni naslov že uporablja drug uporabnik.");   // 409

        // Nova licenca ne sme pripadati drugemu zdravniku
        if (await _db.Zdravniki.AnyAsync(z => z.StLicence == licenca && z.Id != id))
            return Conflict("Zdravnik s to številko licence že obstaja.");   // 409

        zdravnik.Ime = dto.Ime.Trim();
        zdravnik.Priimek = dto.Priimek.Trim();
        zdravnik.StLicence = licenca;
        zdravnik.Uporabnik.Email = email;

        await _db.SaveChangesAsync();
        return NoContent();   // 204
    }

    // Brisanje zdravnika (skupaj z njegovim uporabniškim računom)
    // DELETE /api/zdravniki/5
    [Authorize(Roles = Vloge.Admin)]   // samo administrator (brez žetona → 401, druga vloga → 403)
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Izbrisi(int id)
    {
        var zdravnik = await _db.Zdravniki
            .Include(z => z.Uporabnik)
            .FirstOrDefaultAsync(z => z.Id == id);

        if (zdravnik == null)
            return NotFound("Zdravnik ne obstaja.");   // 404

        // Zdravnika z razpisanimi termini ne brišemo – termini bi ostali brez zdravnika
        if (await _db.Termini.AnyAsync(t => t.ZdravnikId == id))
            return Conflict("Zdravnik ima termine, zato ga ni mogoče izbrisati.");   // 409

        // Izbrišemo uporabniški račun – zapis zdravnika se izbriše samodejno (cascade)
        _db.Uporabniki.Remove(zdravnik.Uporabnik);
        await _db.SaveChangesAsync();
        return NoContent();   // 204
    }
}
