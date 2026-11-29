using Krvko_API.Data;
using Krvko_API.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Krvko_API.Controllers;

// Funkcionalnosti #3 Krvna skupina in #5 Kontaktna številka
// (pozneje sem spadata še #8, #15, #25)
[ApiController]
[Route("api/krvodajalci")]
public class KrvodajalciController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    public KrvodajalciController(KrvkoDbContext db)
    {
        _db = db;
    }

    // Prikaz enega krvodajalca
    // GET /api/krvodajalci/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<KrvodajalecDto>> GetById(int id)
    {
        // Select: iz baze vzamemo samo polja, ki jih rabimo, in jih zapakiramo v DTO.
        // k.Uporabnik.Email → EF sam naredi JOIN na tabelo Uporabnik.
        var krvodajalec = await _db.Krvodajalci
            .Where(k => k.Id == id)
            .Select(k => new KrvodajalecDto(
                k.Id, k.UporabnikId, k.Uporabnik.Email,
                k.Ime, k.Priimek, k.KrvnaSkupina, k.Telefon))
            .FirstOrDefaultAsync();

        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");   // 404

        return Ok(krvodajalec);   // 200
    }

    // #3 Izbira / vnos krvne skupine
    // PUT /api/krvodajalci/5/krvna-skupina
    [HttpPut("{id:int}/krvna-skupina")]
    public async Task<IActionResult> SpremeniKrvnoSkupino(int id, KrvnaSkupinaDto dto)
    {
        // Da je krvna skupina veljavna (A+, 0- ...), je že preveril [AllowedValues] v DTO-ju
        var krvodajalec = await _db.Krvodajalci.FindAsync(id);
        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");   // 404

        krvodajalec.KrvnaSkupina = dto.KrvnaSkupina;
        await _db.SaveChangesAsync();

        return NoContent();   // 204
    }

    // #5 Sprememba kontaktne številke
    // PUT /api/krvodajalci/5/telefon
    [HttpPut("{id:int}/telefon")]
    public async Task<IActionResult> SpremeniTelefon(int id, TelefonDto dto)
    {
        var krvodajalec = await _db.Krvodajalci.FindAsync(id);
        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");   // 404

        krvodajalec.Telefon = dto.Telefon.Trim();
        await _db.SaveChangesAsync();

        return NoContent();   // 204
    }
}
