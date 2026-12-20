using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Controllers;

[ApiController]
[Route("api/vpoklici")]
[Authorize(Roles = Vloge.Admin)]
public class VpokliciController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    public VpokliciController(KrvkoDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<NujniVpoklicDto>>> GetAll([FromQuery] bool? aktiven)
    {
        var query = _db.NujniVpoklici.AsQueryable();
        if (aktiven == true)
            query = query.Where(v => v.ZakljucenOb == null);
        else if (aktiven == false)
            query = query.Where(v => v.ZakljucenOb != null);

        var seznam = await query
            .OrderByDescending(v => v.UstvarjenOb).ThenByDescending(v => v.Id)
            .Select(v => new NujniVpoklicDto(v.Id, v.KrvnaSkupina, v.Sporocilo, v.UstvarjenOb,
                v.ZakljucenOb, v.ZakljucenOb == null, v.Obvestila.Count))
            .ToListAsync();

        return Ok(seznam);
    }

    [HttpPost]
    public async Task<ActionResult<NujniVpoklicDto>> Ustvari(NujniVpoklicUstvariDto dto)
    {
        var sporocilo = dto.Sporocilo.Trim();
        if (sporocilo.Length == 0)
        {
            ModelState.AddModelError(nameof(dto.Sporocilo), "Sporočilo je obvezno.");
            return ValidationProblem(ModelState);
        }

        var vpoklic = new NujniVpoklic
        {
            KrvnaSkupina = dto.KrvnaSkupina,
            Sporocilo = sporocilo,
            UstvarjenOb = DateTime.UtcNow
        };
        _db.NujniVpoklici.Add(vpoklic);
        await _db.SaveChangesAsync();

        var obvescenih = await ObvestiKrvodajalce(vpoklic);

        return CreatedAtAction(nameof(GetAll), null, VDto(vpoklic, obvescenih));
    }

    [HttpPost("{id:int}/obvestila")]
    public async Task<ActionResult<NujniVpoklicDto>> PonovnoObvesti(int id)
    {
        var vpoklic = await _db.NujniVpoklici.FindAsync(id);
        if (vpoklic == null)
            return NotFound("Vpoklic ne obstaja.");

        if (!vpoklic.Aktiven)
            return Conflict("Vpoklic je zaključen, novih obvestil ni mogoče poslati.");

        var novih = await ObvestiKrvodajalce(vpoklic);
        return Ok(VDto(vpoklic, novih));
    }

    [HttpPost("{id:int}/zakljucitev")]
    public async Task<ActionResult<NujniVpoklicDto>> Zakljuci(int id)
    {
        var vpoklic = await _db.NujniVpoklici.FindAsync(id);
        if (vpoklic == null)
            return NotFound("Vpoklic ne obstaja.");

        if (!vpoklic.Aktiven)
            return Conflict("Vpoklic je že zaključen.");

        vpoklic.ZakljucenOb = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var obvescenih = await _db.Obvestila.CountAsync(o => o.NujniVpoklicId == id);
        return Ok(VDto(vpoklic, obvescenih));
    }

    private async Task<int> ObvestiKrvodajalce(NujniVpoklic vpoklic)
    {
        var uporabnikIds = await _db.Krvodajalci
            .Where(k => k.KrvnaSkupina == vpoklic.KrvnaSkupina && k.Uporabnik.Aktiven)
            .Where(k => !_db.Obvestila.Any(o => o.NujniVpoklicId == vpoklic.Id && o.UporabnikId == k.UporabnikId))
            .Select(k => k.UporabnikId)
            .ToListAsync();

        foreach (var uporabnikId in uporabnikIds)
        {
            _db.Obvestila.Add(new Obvestilo
            {
                UporabnikId = uporabnikId,
                NujniVpoklicId = vpoklic.Id,
                PoslanoOb = DateTime.UtcNow,
                Prebrano = false,
                Vsebina = $"Nujni vpoklic za krvno skupino {vpoklic.KrvnaSkupina}: {vpoklic.Sporocilo}"
            });
        }

        await _db.SaveChangesAsync();
        return uporabnikIds.Count;
    }

    private static NujniVpoklicDto VDto(NujniVpoklic v, int obvescenih) =>
        new(v.Id, v.KrvnaSkupina, v.Sporocilo, v.UstvarjenOb, v.ZakljucenOb, v.Aktiven, obvescenih);
}
