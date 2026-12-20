using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using Models;

namespace Krvko_API.Controllers;

// Funkcionalnosti #3 Krvna skupina, #5 Kontaktna številka, #8 Pregled in urejanje krvodajalcev
// (pozneje sem spadata še #15 Pogoji za darovanje in #25 Timer)
[ApiController]
[Route("api/krvodajalci")]
public class KrvodajalciController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    public KrvodajalciController(KrvkoDbContext db)
    {
        _db = db;
    }

    // #8 Pregled krvodajalcev (admin) – z neobveznimi filtri
    // GET /api/krvodajalci
    // GET /api/krvodajalci?krvnaSkupina=0-&iskanje=novak&aktiven=true
    [Authorize(Roles = Vloge.Admin)]   // samo administrator (brez žetona → 401, druga vloga → 403)
    [HttpGet]
    public async Task<ActionResult<List<KrvodajalecDto>>> GetAll(
        [FromQuery] string? krvnaSkupina, [FromQuery] string? iskanje, [FromQuery] bool? aktiven)
    {
        // AsQueryable: poizvedba se še ne izvede – samo jo sestavljamo
        var query = _db.Krvodajalci.AsQueryable();

        if (!string.IsNullOrWhiteSpace(krvnaSkupina))
            query = query.Where(k => k.KrvnaSkupina == krvnaSkupina);

        if (!string.IsNullOrWhiteSpace(iskanje))
            query = query.Where(k => k.Ime.Contains(iskanje) || k.Priimek.Contains(iskanje)
                                  || k.Uporabnik.Email.Contains(iskanje));

        if (aktiven != null)
            query = query.Where(k => k.Uporabnik.Aktiven == aktiven);

        // Šele ToListAsync pošlje SQL v bazo. Select pretvori model v DTO.
        var seznam = await query
            .OrderBy(k => k.Priimek).ThenBy(k => k.Ime)
            .Select(k => new KrvodajalecDto(
                k.Id, k.UporabnikId, k.Uporabnik.Email, k.Uporabnik.Aktiven,
                k.Ime, k.Priimek, k.KrvnaSkupina, k.Telefon, k.Spol, k.DatumRojstva))
            .ToListAsync();

        return Ok(seznam);   // 200 (lahko tudi prazen seznam)
    }

    // Prikaz enega krvodajalca
    // GET /api/krvodajalci/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<KrvodajalecDto>> GetById(int id)
    {
        // k.Uporabnik.Email → EF sam naredi JOIN na tabelo Uporabnik
        var krvodajalec = await _db.Krvodajalci
            .Where(k => k.Id == id)
            .Select(k => new KrvodajalecDto(
                k.Id, k.UporabnikId, k.Uporabnik.Email, k.Uporabnik.Aktiven,
                k.Ime, k.Priimek, k.KrvnaSkupina, k.Telefon, k.Spol, k.DatumRojstva))
            .FirstOrDefaultAsync();

        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");   // 404

        return Ok(krvodajalec);   // 200
    }

    // #8 Urejanje krvodajalca (admin)
    // PUT /api/krvodajalci/5
    [Authorize(Roles = Vloge.Admin)]   // samo administrator (brez žetona → 401, druga vloga → 403)
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Uredi(int id, KrvodajalecUrediDto dto)
    {
        if (dto.KrvnaSkupina != null && !KrvneSkupine.Vse.Contains(dto.KrvnaSkupina))
            ModelState.AddModelError(nameof(dto.KrvnaSkupina), Pravila.KrvnaSkupinaNapaka);

        if (Pomocniki.IzracunajStarost(dto.DatumRojstva!.Value) < Pravila.MinStarost)
            ModelState.AddModelError(nameof(dto.DatumRojstva), $"Krvodajalec mora biti star vsaj {Pravila.MinStarost} let.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);   // 400

        var krvodajalec = await _db.Krvodajalci.FindAsync(id);
        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");   // 404

        krvodajalec.Ime = dto.Ime.Trim();
        krvodajalec.Priimek = dto.Priimek.Trim();
        krvodajalec.Telefon = dto.Telefon.Trim();
        krvodajalec.Spol = dto.Spol;
        krvodajalec.DatumRojstva = dto.DatumRojstva!.Value;
        krvodajalec.KrvnaSkupina = dto.KrvnaSkupina;

        await _db.SaveChangesAsync();
        return NoContent();   // 204
    }

    // #8 Aktivacija / deaktivacija računa (admin)
    // PUT /api/krvodajalci/5/status   telo: { "aktiven": false }
    [Authorize(Roles = Vloge.Admin)]   // samo administrator (brez žetona → 401, druga vloga → 403)
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> SpremeniStatus(int id, StatusRacunaDto dto)
    {
        // Include: rabimo tudi Uporabnika, ker je polje Aktiven na njem
        var krvodajalec = await _db.Krvodajalci
            .Include(k => k.Uporabnik)
            .FirstOrDefaultAsync(k => k.Id == id);

        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");   // 404

        krvodajalec.Uporabnik.Aktiven = dto.Aktiven!.Value;
        await _db.SaveChangesAsync();
        return NoContent();   // 204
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

    // #11 Izbira lokacije darovanja
    // PUT /api/krvodajalci/5/lokacija   telo: { "lokacijaId": 2 }
    [HttpPut("{id:int}/lokacija")]
    public async Task<IActionResult> IzberiLokacijo(int id, IzbiraLokacijeDto dto)
    {
        var krvodajalec = await _db.Krvodajalci.FindAsync(id);
        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");   // 404

        var lokacija = await _db.Lokacije.FindAsync(dto.LokacijaId!.Value);
        if (lokacija == null || !lokacija.Aktivna)
        {
            ModelState.AddModelError(nameof(dto.LokacijaId), "Lokacija ne obstaja ali ni aktivna.");
            return ValidationProblem(ModelState);   // 400
        }

        krvodajalec.LokacijaDarovanjaId = lokacija.Id;   // prepiše prejšnjo izbiro
        await _db.SaveChangesAsync();
        return NoContent();   // 204
    }

    // #11 Prikaz izbrane lokacije
    // GET /api/krvodajalci/5/lokacija
    [HttpGet("{id:int}/lokacija")]
    public async Task<ActionResult<LokacijaDto>> GetIzbranoLokacijo(int id)
    {
        var krvodajalec = await _db.Krvodajalci
            .Include(k => k.LokacijaDarovanja)
            .FirstOrDefaultAsync(k => k.Id == id);

        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");   // 404

        var l = krvodajalec.LokacijaDarovanja;
        if (l == null)
            return NotFound("Krvodajalec še nima izbrane lokacije.");   // 404

        return Ok(new LokacijaDto(l.Id, l.Naziv, l.Naslov, l.Mesto, l.Regija, l.Prostor));   // 200
    }

    // #15 Preverjanje pogojev za darovanje
    // GET /api/krvodajalci/5/pogoji
    // Pravila: starost MinStarost–65 let, razmik od zadnjega darovanja 3 mesece (M) / 4 mesece (Ž)
    [HttpGet("{id:int}/pogoji")]
    public async Task<ActionResult<PogojiDarovanjaDto>> PreveriPogoje(int id)
    {
        var krvodajalec = await _db.Krvodajalci.FindAsync(id);
        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");   // 404

        const int maxStarost = 65;
        var zdaj = DateTime.UtcNow;
        var razlogi = new List<string>();

        // Starost
        var danes = DateOnly.FromDateTime(zdaj);
        var starost = danes.Year - krvodajalec.DatumRojstva.Year;
        if (krvodajalec.DatumRojstva > danes.AddYears(-starost))
            starost--;

        if (starost < Pravila.MinStarost)
            razlogi.Add($"Krvodajalec mora biti star vsaj {Pravila.MinStarost} let.");
        else if (starost > maxStarost)
            razlogi.Add($"Krvodajalec ne sme biti starejši od {maxStarost} let.");

        // Zadnje OPRAVLJENO darovanje. Upoštevamo darovanja prek termina (#16) IN
        // ročno zapisana darovanja (#21, polje datum_darovanja) – enako kot timer (#25).
        var opravljena = await _db.Darovanja
            .Where(d => d.KrvodajalecId == id && d.Status == StatusiDarovanja.Opravljeno)
            .Select(d => new
            {
                d.DatumDarovanja,
                TerminCas = d.Termin != null ? d.Termin.DatumCasDogodka : (DateTime?)null
            })
            .ToListAsync();

        // Max nad praznim seznamom (ali samimi null) vrne null = še ni darovanj
        var zadnje = opravljena
            .Select(z => z.DatumDarovanja != null
                ? z.DatumDarovanja.Value.ToDateTime(TimeOnly.MinValue)
                : z.TerminCas)
            .Max();

        DateTime? naslednje = null;
        if (zadnje != null)
        {
            var razmik = krvodajalec.Spol == "Z" ? 4 : 3;   // meseci
            naslednje = zadnje.Value.AddMonths(razmik);

            if (zdaj < naslednje)
                razlogi.Add($"Od zadnjega darovanja še ni minilo {razmik} mesecev. " +
                            $"Naslednje darovanje je mogoče od {naslednje.Value.ToString("d. M. yyyy", CultureInfo.InvariantCulture)}.");
        }

        return Ok(new PogojiDarovanjaDto(razlogi.Count == 0, starost, zadnje, naslednje, razlogi));   // 200
    }
}
