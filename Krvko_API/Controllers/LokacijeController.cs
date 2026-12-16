using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Controllers;

// Funkcionalnosti #9 Iskanje lokacij in #10 Prikaz podrobnosti lokacije
// Iskanje in podrobnosti so javni, dodajanje/urejanje/brisanje lokacij pa samo za administratorja.
[ApiController]
[Route("api/lokacije")]
public class LokacijeController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    public LokacijeController(KrvkoDbContext db)
    {
        _db = db;
    }

    // #9 Iskanje lokacij
    // GET /api/lokacije                          → vse lokacije
    // GET /api/lokacije?iskanje=transfuzij       → iskanje po nazivu, naslovu ali mestu
    // GET /api/lokacije?mesto=Maribor&regija=Podravska   → filtra (osnova za #12)
    [HttpGet]
    public async Task<ActionResult<List<LokacijaDto>>> Isci(
        [FromQuery] string? iskanje, [FromQuery] string? mesto, [FromQuery] string? regija)
    {
        var query = _db.Lokacije.AsQueryable();

        // Contains se prevede v SQL LIKE '%...%'. MySQL privzeto ne loči velikih in malih črk.
        if (!string.IsNullOrWhiteSpace(iskanje))
            query = query.Where(l => l.Naziv.Contains(iskanje) || l.Naslov.Contains(iskanje)
                                  || l.Mesto.Contains(iskanje));

        if (!string.IsNullOrWhiteSpace(mesto))
            query = query.Where(l => l.Mesto == mesto);

        if (!string.IsNullOrWhiteSpace(regija))
            query = query.Where(l => l.Regija == regija);

        var lokacije = await query
            .OrderBy(l => l.Mesto).ThenBy(l => l.Naziv)
            .Select(l => new LokacijaDto(l.Id, l.Naziv, l.Naslov, l.Mesto, l.Regija, l.Prostor))
            .ToListAsync();

        return Ok(lokacije);   // 200 (lahko prazen seznam – "ni zadetkov" ni napaka)
    }

    // #10 Prikaz podrobnosti lokacije
    // GET /api/lokacije/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<LokacijaPodrobnostiDto>> GetById(int id)
    {
        var lokacija = await _db.Lokacije.FindAsync(id);
        if (lokacija == null)
            return NotFound("Lokacija ne obstaja.");   // 404

        // Prihodnji termini na tej lokaciji, ki imajo še prosta mesta
        var zdaj = DateTime.UtcNow;
        var termini = await _db.Termini
            .Where(t => t.LokacijaDarovanjaId == id && t.DatumCasDogodka > zdaj && t.ProstaMesta > 0)
            .OrderBy(t => t.DatumCasDogodka)
            .Select(t => new TerminKratkoDto(
                t.Id, t.DatumCasDogodka, t.ProstaMesta,
                t.Zdravnik.Ime + " " + t.Zdravnik.Priimek))   // EF sam naredi JOIN na Zdravnika
            .ToListAsync();

        var rezultat = new LokacijaPodrobnostiDto(
            lokacija.Id, lokacija.Naziv, lokacija.Naslov, lokacija.Mesto,
            lokacija.Regija, lokacija.Prostor, termini.Count, termini);

        return Ok(rezultat);   // 200
    }

    // Dodajanje lokacije (admin)
    // POST /api/lokacije
    [Authorize(Roles = Vloge.Admin)]   // samo administrator (brez žetona → 401, druga vloga → 403)
    [HttpPost]
    public async Task<ActionResult<LokacijaDto>> Ustvari(LokacijaUstvariDto dto)
    {
        var lokacija = new LokacijaDarovanja
        {
            Naziv = dto.Naziv.Trim(),
            Naslov = dto.Naslov.Trim(),
            Mesto = dto.Mesto.Trim(),
            Regija = dto.Regija?.Trim(),
            Prostor = dto.Prostor?.Trim()
        };

        _db.Lokacije.Add(lokacija);      // pripravi INSERT
        await _db.SaveChangesAsync();    // izvede ga; po tem ima lokacija.Id vrednost iz baze

        var rezultat = new LokacijaDto(lokacija.Id, lokacija.Naziv, lokacija.Naslov,
            lokacija.Mesto, lokacija.Regija, lokacija.Prostor);

        // 201 Created + glava Location: /api/lokacije/{id}
        return CreatedAtAction(nameof(GetById), new { id = lokacija.Id }, rezultat);
    }

    // Urejanje lokacije (admin)
    // PUT /api/lokacije/5
    [Authorize(Roles = Vloge.Admin)]   // samo administrator (brez žetona → 401, druga vloga → 403)
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Uredi(int id, LokacijaUstvariDto dto)
    {
        var lokacija = await _db.Lokacije.FindAsync(id);
        if (lokacija == null)
            return NotFound("Lokacija ne obstaja.");   // 404

        lokacija.Naziv = dto.Naziv.Trim();
        lokacija.Naslov = dto.Naslov.Trim();
        lokacija.Mesto = dto.Mesto.Trim();
        lokacija.Regija = dto.Regija?.Trim();
        lokacija.Prostor = dto.Prostor?.Trim();

        await _db.SaveChangesAsync();   // EF ve, katera polja so se spremenila, in naredi UPDATE
        return NoContent();             // 204
    }

    // Brisanje lokacije (admin)
    // DELETE /api/lokacije/5
    [Authorize(Roles = Vloge.Admin)]   // samo administrator (brez žetona → 401, druga vloga → 403)
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Izbrisi(int id)
    {
        var lokacija = await _db.Lokacije.FindAsync(id);
        if (lokacija == null)
            return NotFound("Lokacija ne obstaja.");   // 404

        // Lokacije s termini ne brišemo – baza bi sicer zbrisala tudi termine in darovanja
        if (await _db.Termini.AnyAsync(t => t.LokacijaDarovanjaId == id))
            return Conflict("Lokacija ima termine, zato je ni mogoče izbrisati.");   // 409

        if (await _db.Darovanja.AnyAsync(d => d.LokacijaDarovanjaId == id))
            return Conflict("Na lokaciji so zabeležena darovanja, zato je ni mogoče izbrisati.");

        _db.Lokacije.Remove(lokacija);
        await _db.SaveChangesAsync();
        return NoContent();   // 204
    }
}
