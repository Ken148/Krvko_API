using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Controllers;

// #13 (priprava) – admin določi, na katerih lokacijah sme zdravnik upravljati urnike
[ApiController]
[Route("api/zdravniki/{zdravnikId:int}/lokacije")]
public class ZdravnikLokacijeController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    public ZdravnikLokacijeController(KrvkoDbContext db)
    {
        _db = db;
    }

    // GET /api/zdravniki/5/lokacije
    [Authorize(Roles = Vloge.Admin + "," + Vloge.Zdravnik)]
    [HttpGet]
    public async Task<ActionResult<List<LokacijaDto>>> GetAll(int zdravnikId)
    {
        if (!await _db.Zdravniki.AnyAsync(z => z.Id == zdravnikId))
            return NotFound("Zdravnik ne obstaja.");

        var lokacije = await _db.ZdravnikLokacije
            .Where(zl => zl.ZdravnikId == zdravnikId)
            .Select(zl => zl.LokacijaDarovanja)
            .OrderBy(l => l.Mesto).ThenBy(l => l.Naziv)
            .Select(l => new LokacijaDto(l.Id, l.Naziv, l.Naslov, l.Mesto, l.Regija, l.Prostor))
            .ToListAsync();

        return Ok(lokacije);
    }

    // PUT /api/zdravniki/5/lokacije   telo: { "lokacijaIds": [1, 2] }
    // Seznam se vsakič nastavi v celoti.
    [Authorize(Roles = Vloge.Admin)]
    [HttpPut]
    public async Task<IActionResult> Nastavi(int zdravnikId, ZdravnikLokacijeDto dto)
    {
        if (!await _db.Zdravniki.AnyAsync(z => z.Id == zdravnikId))
            return NotFound("Zdravnik ne obstaja.");

        var ids = dto.LokacijaIds.Distinct().ToList();

        if (await _db.Lokacije.CountAsync(l => ids.Contains(l.Id)) != ids.Count)
        {
            ModelState.AddModelError(nameof(dto.LokacijaIds), "Ena ali več lokacij ne obstaja.");
            return ValidationProblem(ModelState);   // 400
        }

        var trenutne = await _db.ZdravnikLokacije
            .Where(zl => zl.ZdravnikId == zdravnikId)
            .ToListAsync();

        var zaOdstranitev = trenutne.Where(zl => !ids.Contains(zl.LokacijaDarovanjaId)).ToList();

        // Lokacije ne moremo odvzeti, če ima zdravnik tam še prihodnje termine
        if (zaOdstranitev.Count > 0)
        {
            var odstranjeneIds = zaOdstranitev.Select(zl => zl.LokacijaDarovanjaId).ToList();
            var zdaj = DateTime.UtcNow;
            if (await _db.Termini.AnyAsync(t => t.ZdravnikId == zdravnikId
                    && odstranjeneIds.Contains(t.LokacijaDarovanjaId) && t.DatumCasDogodka > zdaj))
                return Conflict("Zdravnik ima na odstranjeni lokaciji še prihodnje termine.");   // 409
        }

        var obstojeceIds = trenutne.Select(zl => zl.LokacijaDarovanjaId).ToHashSet();

        _db.ZdravnikLokacije.RemoveRange(zaOdstranitev);
        foreach (var id in ids.Where(i => !obstojeceIds.Contains(i)))
            _db.ZdravnikLokacije.Add(new ZdravnikLokacija { ZdravnikId = zdravnikId, LokacijaDarovanjaId = id });

        await _db.SaveChangesAsync();
        return NoContent();   // 204
    }
}