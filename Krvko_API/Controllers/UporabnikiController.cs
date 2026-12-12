using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Krvko_API.Controllers;

// Funkcionalnost #4 Sprememba e-pošte (velja za vse vloge, zato je pri Uporabniku)
[ApiController]
[Route("api/uporabniki")]
public class UporabnikiController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    public UporabnikiController(KrvkoDbContext db)
    {
        _db = db;
    }

    // Prikaz uporabnika (za preverjanje, ali je sprememba uspela)
    // GET /api/uporabniki/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<UporabnikDto>> GetById(int id)
    {
        var u = await _db.Uporabniki.FindAsync(id);
        if (u == null)
            return NotFound("Uporabnik ne obstaja.");   // 404

        return Ok(new UporabnikDto(u.Id, u.Email, u.Aktiven, u.UstvarjenOb));
    }

    // #4 Sprememba e-pošte
    // PUT /api/uporabniki/5/email
    [HttpPut("{id:int}/email")]
    public async Task<IActionResult> SpremeniEmail(int id, SpremembaEmailDto dto)
    {
        var uporabnik = await _db.Uporabniki.FindAsync(id);
        if (uporabnik == null)
            return NotFound("Uporabnik ne obstaja.");   // 404

        // Za varnost: e-pošto lahko spremeni samo nekdo, ki pozna geslo
        if (!Pomocniki.PreveriGeslo(uporabnik, dto.Geslo))
            return Unauthorized("Napačno geslo.");   // 401

        var novEmail = Pomocniki.NormalizirajEmail(dto.NovEmail);

        if (novEmail == uporabnik.Email)
            return BadRequest("Nova e-pošta je enaka trenutni.");   // 400

        // Nov naslov ne sme pripadati drugemu uporabniku
        if (await _db.Uporabniki.AnyAsync(u => u.Email == novEmail && u.Id != id))
            return Conflict("Ta e-poštni naslov že uporablja drug uporabnik.");   // 409

        uporabnik.Email = novEmail;
        await _db.SaveChangesAsync();   // EF zazna spremembo in naredi UPDATE

        return NoContent();   // 204 – uspelo, ni česa vrniti
    }
}
