using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Controllers;

[ApiController]
[Route("api/obvestila")]
[Authorize]
public class ObvestilaController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    public ObvestilaController(KrvkoDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<ObvestiloDto>>> GetMoja([FromQuery] bool? prebrano)
    {
        var uporabnikId = Pomocniki.IdUporabnika(User);
        if (uporabnikId == null)
            return Unauthorized("Neveljaven žeton.");

        var query = _db.Obvestila.Where(o => o.UporabnikId == uporabnikId);

        if (prebrano != null)
            query = query.Where(o => o.Prebrano == prebrano);

        var seznam = await query
            .OrderByDescending(o => o.PoslanoOb).ThenByDescending(o => o.Id)
            .Select(o => new ObvestiloDto(o.Id, o.Vsebina, o.Prebrano, o.PoslanoOb, o.TerminId, o.NujniVpoklicId))
            .ToListAsync();

        return Ok(seznam);
    }

    [HttpPut("{id:int}/prebrano")]
    public async Task<IActionResult> OznaciPrebrano(int id)
    {
        var obvestilo = await _db.Obvestila.FindAsync(id);
        if (obvestilo == null)
            return NotFound("Obvestilo ne obstaja.");

        if (obvestilo.UporabnikId != Pomocniki.IdUporabnika(User))
            return StatusCode(StatusCodes.Status403Forbidden, "Označiš lahko samo svoja obvestila.");

        if (!obvestilo.Prebrano)
        {
            obvestilo.Prebrano = true;
            await _db.SaveChangesAsync();
        }

        return NoContent();
    }

    [Authorize(Roles = Vloge.Admin)]
    [HttpPost]
    public async Task<ActionResult<ObvestiloDto>> Poslji(ObvestiloUstvariDto dto)
    {
        if (!await _db.Uporabniki.AnyAsync(u => u.Id == dto.UporabnikId))
            return NotFound("Uporabnik ne obstaja.");

        var obvestilo = new Obvestilo
        {
            UporabnikId = dto.UporabnikId!.Value,
            Vsebina = dto.Vsebina.Trim(),
            Prebrano = false,
            PoslanoOb = DateTime.UtcNow
        };

        _db.Obvestila.Add(obvestilo);
        await _db.SaveChangesAsync();

        var rezultat = new ObvestiloDto(obvestilo.Id, obvestilo.Vsebina, obvestilo.Prebrano,
            obvestilo.PoslanoOb, obvestilo.TerminId);

        return CreatedAtAction(nameof(GetMoja), null, rezultat);
    }
}
