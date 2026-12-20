using System.Globalization;
using System.Security.Claims;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Controllers;

// Funkcionalnost #13 Upravljanje urnikov lokacij (zdravnik)
// Zdravnik poda obdobje (od–do), API ga razreže na termine enake dolžine.
[ApiController]
[Route("api/termini")]
public class TerminiController : ControllerBase
{
    private const int MaxTerminovNaUrnik = 50;

    private readonly KrvkoDbContext _db;

    public TerminiController(KrvkoDbContext db)
    {
        _db = db;
    }

    // Id uporabnika preberemo iz žetona.
    // POZOR: če ZetonStoritev Id zapiše v drug claim, popravi tukaj.
    private async Task<Zdravnik?> TrenutniZdravnikAsync()
    {
        var vrednost = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!int.TryParse(vrednost, out var uporabnikId))
            return null;

        return await _db.Zdravniki.FirstOrDefaultAsync(z => z.UporabnikId == uporabnikId);
    }

    private Task<bool> SmeUpravljatiLokacijo(int zdravnikId, int lokacijaId) =>
        _db.ZdravnikLokacije.AnyAsync(zl => zl.ZdravnikId == zdravnikId && zl.LokacijaDarovanjaId == lokacijaId);

    // GET /api/termini/moji?lokacijaId=3
    [Authorize(Roles = Vloge.Zdravnik)]
    [HttpGet("moji")]
    public async Task<ActionResult<List<TerminDto>>> Moji([FromQuery] int? lokacijaId)
    {
        var zdravnik = await TrenutniZdravnikAsync();
        if (zdravnik == null)
            return StatusCode(StatusCodes.Status403Forbidden, "Zdravnik ni najden.");

        var query = _db.Termini.Where(t => t.ZdravnikId == zdravnik.Id);
        if (lokacijaId != null)
            query = query.Where(t => t.LokacijaDarovanjaId == lokacijaId);

        var seznam = await query
            .OrderBy(t => t.DatumCasDogodka)
            .Select(t => new TerminDto(t.Id, t.LokacijaDarovanjaId, t.ZdravnikId, t.DatumCasDogodka, t.ProstaMesta, t.Odpovedan))
            .ToListAsync();

        return Ok(seznam);
    }

    // POST /api/termini/urnik
    // { "lokacijaId": 3, "od": "2027-01-10T08:00:00", "do": "2027-01-10T10:00:00",
    //   "trajanjeMinut": 30, "prostaMesta": 5 }   → 4 termini
    // veljaven → 201, prekrivanje → 409, tuja lokacija → 403
    [Authorize(Roles = Vloge.Zdravnik)]
    [HttpPost("urnik")]
    public async Task<ActionResult<List<TerminDto>>> DodajUrnik(UrnikUstvariDto dto)
    {
        var zdravnik = await TrenutniZdravnikAsync();
        if (zdravnik == null)
            return StatusCode(StatusCodes.Status403Forbidden, "Zdravnik ni najden.");

        var od = dto.Od!.Value;
        var konec = dto.Do!.Value;
        var trajanje = TimeSpan.FromMinutes(dto.TrajanjeMinut);

        if (od >= konec)
            ModelState.AddModelError(nameof(dto.Do), "Konec urnika mora biti po začetku.");
        else if (od <= DateTime.UtcNow)
            ModelState.AddModelError(nameof(dto.Od), "Urnik mora biti v prihodnosti.");
        else
        {
            var stevilo = (int)((konec - od) / trajanje);
            if (stevilo < 1)
                ModelState.AddModelError(nameof(dto.Do), "Obdobje je prekratko za en termin.");
            else if (stevilo > MaxTerminovNaUrnik)
                ModelState.AddModelError(nameof(dto.Do), $"En urnik lahko ustvari največ {MaxTerminovNaUrnik} terminov.");
        }

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);   // 400

        var lokacijaId = dto.LokacijaId!.Value;

        if (!await SmeUpravljatiLokacijo(zdravnik.Id, lokacijaId))
            return StatusCode(StatusCodes.Status403Forbidden, "Na tej lokaciji ne smete upravljati urnikov.");   // 403

        var lokacija = await _db.Lokacije.FindAsync(lokacijaId);
        if (lokacija == null || !lokacija.Aktivna)
        {
            ModelState.AddModelError(nameof(dto.LokacijaId), "Lokacija ne obstaja ali ni aktivna.");
            return ValidationProblem(ModelState);
        }

        var zacetki = new List<DateTime>();
        for (var t = od; t + trajanje <= konec; t += trajanje)
            zacetki.Add(t);

        // Termin hrani samo začetek, zato gledamo, ali kak obstoječ začetek pade v [od, konec)
        var konecZadnjega = zacetki[^1] + trajanje;
        if (await _db.Termini.AnyAsync(t => t.ZdravnikId == zdravnik.Id && !t.Odpovedan
                && t.DatumCasDogodka >= od && t.DatumCasDogodka < konecZadnjega))
            return Conflict("Urnik se prekriva z že obstoječimi termini.");   // 409

        var termini = zacetki.Select(z => new Termin
        {
            ZdravnikId = zdravnik.Id,
            LokacijaDarovanjaId = lokacijaId,
            DatumCasDogodka = z,
            ProstaMesta = dto.ProstaMesta
        }).ToList();

        _db.Termini.AddRange(termini);
        await _db.SaveChangesAsync();

        var rezultat = termini
            .Select(t => new TerminDto(t.Id, t.LokacijaDarovanjaId, t.ZdravnikId, t.DatumCasDogodka, t.ProstaMesta, t.Odpovedan))
            .ToList();

        return Created($"/api/termini/moji?lokacijaId={lokacijaId}", rezultat);   // 201
    }

    // PUT /api/termini/12   { "datumCasDogodka": "2027-01-10T12:00:00", "prostaMesta": 3 }
    [Authorize(Roles = Vloge.Zdravnik)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Uredi(int id, TerminUrediDto dto)
    {
        var zdravnik = await TrenutniZdravnikAsync();
        if (zdravnik == null)
            return StatusCode(StatusCodes.Status403Forbidden, "Zdravnik ni najden.");

        var termin = await _db.Termini.FindAsync(id);
        if (termin == null)
            return NotFound("Termin ne obstaja.");   // 404

        if (termin.ZdravnikId != zdravnik.Id || !await SmeUpravljatiLokacijo(zdravnik.Id, termin.LokacijaDarovanjaId))
            return StatusCode(StatusCodes.Status403Forbidden, "Tega termina ne smete urejati.");   // 403

        if (termin.Odpovedan)
            return Conflict("Termin je odpovedan, zato ga ni mogoče urejati.");

        var novCas = dto.DatumCasDogodka!.Value;
        var casSeSpreminja = novCas != termin.DatumCasDogodka;

        if (casSeSpreminja && novCas <= DateTime.UtcNow)
        {
            ModelState.AddModelError(nameof(dto.DatumCasDogodka), "Termin mora biti v prihodnosti.");
            return ValidationProblem(ModelState);   // 400
        }

        if (casSeSpreminja && await _db.Termini.AnyAsync(t => t.Id != id && !t.Odpovedan
                && t.ZdravnikId == zdravnik.Id && t.DatumCasDogodka == novCas))
            return Conflict("Ob tem času že imate drug termin.");   // 409

        var staroCas = termin.DatumCasDogodka;
        termin.DatumCasDogodka = novCas;
        termin.ProstaMesta = dto.ProstaMesta!.Value;

        if (casSeSpreminja)
        {
            // Obvestimo krvodajalce z aktivno rezervacijo
            var uporabnikIds = await _db.Darovanja
                .Where(d => d.TerminId == id && d.Status == StatusiDarovanja.Rezervirano)
                .Select(d => d.Krvodajalec.UporabnikId)
                .ToListAsync();

            var oblika = "d. M. yyyy 'ob' HH:mm";
            foreach (var uporabnikId in uporabnikIds)
            {
                _db.Obvestila.Add(new Obvestilo
                {
                    UporabnikId = uporabnikId,
                    TerminId = id,
                    PoslanoOb = DateTime.UtcNow,
                    Prebrano = false,
                    Vsebina = $"Vaš termin darovanja je bil prestavljen z " +
                              $"{staroCas.ToString(oblika, CultureInfo.InvariantCulture)} na " +
                              $"{novCas.ToString(oblika, CultureInfo.InvariantCulture)}."
                });
            }
        }

        await _db.SaveChangesAsync();
        return NoContent();   // 204
    }

    // DELETE /api/termini/12
    [Authorize(Roles = Vloge.Zdravnik)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Izbrisi(int id)
    {
        var zdravnik = await TrenutniZdravnikAsync();
        if (zdravnik == null)
            return StatusCode(StatusCodes.Status403Forbidden, "Zdravnik ni najden.");

        var termin = await _db.Termini.FindAsync(id);
        if (termin == null)
            return NotFound("Termin ne obstaja.");

        if (termin.ZdravnikId != zdravnik.Id || !await SmeUpravljatiLokacijo(zdravnik.Id, termin.LokacijaDarovanjaId))
            return StatusCode(StatusCodes.Status403Forbidden, "Tega termina ne smete brisati.");

        // Termina z darovanji ne brišemo (cascade bi zbrisal tudi darovanja)
        if (await _db.Darovanja.AnyAsync(d => d.TerminId == id))
            return Conflict("Termin ima darovanja, zato ga ni mogoče izbrisati.");   // 409

        _db.Termini.Remove(termin);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = Vloge.Zdravnik)]
    [HttpPost("{id:int}/odpoved")]
    public async Task<ActionResult<OdpovedTerminaDto>> Odpovej(int id)
    {
        var zdravnik = await TrenutniZdravnikAsync();
        if (zdravnik == null)
            return StatusCode(StatusCodes.Status403Forbidden, "Zdravnik ni najden.");

        var termin = await _db.Termini.FindAsync(id);
        if (termin == null)
            return NotFound("Termin ne obstaja.");

        if (termin.ZdravnikId != zdravnik.Id)
            return StatusCode(StatusCodes.Status403Forbidden, "Tujega termina ne morete odpovedati.");

        if (termin.Odpovedan)
            return Conflict("Termin je že odpovedan.");

        if (termin.DatumCasDogodka <= DateTime.UtcNow)
            return Conflict("Termin je že potekel, odpoved ni več mogoča.");

        var rezervacije = await _db.Darovanja
            .Include(d => d.Krvodajalec)
            .Where(d => d.TerminId == id && d.Status == StatusiDarovanja.Rezervirano)
            .ToListAsync();

        var cas = termin.DatumCasDogodka.ToString("d. M. yyyy 'ob' HH:mm", CultureInfo.InvariantCulture);
        foreach (var d in rezervacije)
        {
            d.Status = StatusiDarovanja.Preklicano;
            _db.Obvestila.Add(new Obvestilo
            {
                UporabnikId = d.Krvodajalec.UporabnikId,
                TerminId = id,
                PoslanoOb = DateTime.UtcNow,
                Prebrano = false,
                Vsebina = $"Vaš termin darovanja {cas} je bil odpovedan, ker zdravnik ne bo prisoten. " +
                          "Vaša rezervacija je preklicana, prosimo, izberite nov termin."
            });
        }

        termin.Odpovedan = true;
        termin.ProstaMesta = 0;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("Termin se je medtem spremenil, poskusite znova.");
        }

        return Ok(new OdpovedTerminaDto(termin.Id, termin.DatumCasDogodka, rezervacije.Count));
    }

    [Authorize(Roles = Vloge.Admin)]
    [HttpPut("{id:int}/zdravnik")]
    public async Task<ActionResult<ZamenjavaZdravnikaRezultatDto>> ZamenjajZdravnika(int id, ZamenjavaZdravnikaDto dto)
    {
        var termin = await _db.Termini.FindAsync(id);
        if (termin == null)
            return NotFound("Termin ne obstaja.");

        var novZdravnik = await _db.Zdravniki
            .Include(z => z.Uporabnik)
            .FirstOrDefaultAsync(z => z.Id == dto.ZdravnikId);
        if (novZdravnik == null || !novZdravnik.Uporabnik.Aktiven)
        {
            ModelState.AddModelError(nameof(dto.ZdravnikId), "Zdravnik ne obstaja ali ni aktiven.");
            return ValidationProblem(ModelState);
        }

        if (termin.Odpovedan)
            return Conflict("Termin je odpovedan.");

        if (termin.DatumCasDogodka <= DateTime.UtcNow)
            return Conflict("Termin je že potekel.");

        if (termin.ZdravnikId == novZdravnik.Id)
            return Conflict("Ta zdravnik že vodi termin.");

        if (!await SmeUpravljatiLokacijo(novZdravnik.Id, termin.LokacijaDarovanjaId))
            return Conflict("Zdravnik nima dovoljenja za lokacijo termina.");

        if (await _db.Termini.AnyAsync(t => t.Id != id && !t.Odpovedan
                && t.ZdravnikId == novZdravnik.Id && t.DatumCasDogodka == termin.DatumCasDogodka))
            return Conflict("Zdravnik ima ob tem času že drug termin.");

        var uporabnikIds = await _db.Darovanja
            .Where(d => d.TerminId == id && d.Status == StatusiDarovanja.Rezervirano)
            .Select(d => d.Krvodajalec.UporabnikId)
            .ToListAsync();

        var imeZdravnika = $"{novZdravnik.Ime} {novZdravnik.Priimek}";
        var cas = termin.DatumCasDogodka.ToString("d. M. yyyy 'ob' HH:mm", CultureInfo.InvariantCulture);
        foreach (var uporabnikId in uporabnikIds)
        {
            _db.Obvestila.Add(new Obvestilo
            {
                UporabnikId = uporabnikId,
                TerminId = id,
                PoslanoOb = DateTime.UtcNow,
                Prebrano = false,
                Vsebina = $"Zdravnik za vaš termin darovanja {cas} je bil zamenjan. Novi zdravnik: {imeZdravnika}."
            });
        }

        termin.ZdravnikId = novZdravnik.Id;
        await _db.SaveChangesAsync();

        return Ok(new ZamenjavaZdravnikaRezultatDto(termin.Id, novZdravnik.Id, imeZdravnika, uporabnikIds.Count));
    }

    // #16 Naročanje na termin (krvodajalec)
    // POST /api/termini/12/rezervacija
    // prost → 201, zaseden ali že rezerviran → 409, neobstoječ → 404
    [Authorize(Roles = Vloge.Krvodajalec)]
    [HttpPost("{id:int}/rezervacija")]
    public async Task<ActionResult<RezervacijaDto>> Rezerviraj(int id)
    {
        // Krvodajalca določimo iz žetona, da nihče ne more naročiti nekoga drugega
        var vrednost = User.FindFirstValue("sub");
        if (!int.TryParse(vrednost, out var uporabnikId))
            return StatusCode(StatusCodes.Status403Forbidden, "Krvodajalec ni najden.");

        var krvodajalec = await _db.Krvodajalci.FirstOrDefaultAsync(k => k.UporabnikId == uporabnikId);
        if (krvodajalec == null)
            return StatusCode(StatusCodes.Status403Forbidden, "Krvodajalec ni najden.");

        var termin = await _db.Termini.FindAsync(id);
        if (termin == null)
            return NotFound("Termin ne obstaja.");   // 404

        if (termin.Odpovedan)
            return Conflict("Termin je odpovedan.");

        if (termin.DatumCasDogodka <= DateTime.UtcNow)
            return Conflict("Termin je že potekel.");   // 409

        // Preklicana rezervacija ne šteje – po preklicu se lahko naroči znova
        if (await _db.Darovanja.AnyAsync(d => d.TerminId == id && d.KrvodajalecId == krvodajalec.Id
                && d.Status != StatusiDarovanja.Preklicano))
            return Conflict("Na ta termin ste že naročeni.");   // 409

        if (termin.ProstaMesta <= 0)
            return Conflict("Termin je zaseden.");   // 409

        var darovanje = new Darovanje
        {
            KrvodajalecId = krvodajalec.Id,
            TerminId = id,
            Status = StatusiDarovanja.Rezervirano
        };
        _db.Darovanja.Add(darovanje);
        termin.ProstaMesta--;

        try
        {
            await _db.SaveChangesAsync();   // oboje se shrani v eni transakciji
        }
        catch (DbUpdateConcurrencyException)
        {
            // Nekdo je medtem spremenil število prostih mest
            return Conflict("Termin se je medtem spremenil, poskusite znova.");
        }

        return StatusCode(StatusCodes.Status201Created,
            new RezervacijaDto(darovanje.Id, id, termin.DatumCasDogodka, darovanje.Status));
    }

    // #19 Pregled rezervacij na terminu: zdravnik vidi, koga pričakovati, in id-je za potrditev
    // GET /api/termini/12/rezervacije
    // lasten termin → 200, tuj termin → 403, neobstoječ → 404 (odjavljene rezervacije niso v seznamu)
    [Authorize(Roles = Vloge.Zdravnik)]
    [HttpGet("{id:int}/rezervacije")]
    public async Task<ActionResult<List<RezervacijaPregledDto>>> Rezervacije(int id)
    {
        var zdravnik = await TrenutniZdravnikAsync();
        if (zdravnik == null)
            return StatusCode(StatusCodes.Status403Forbidden, "Zdravnik ni najden.");

        var termin = await _db.Termini.FindAsync(id);
        if (termin == null)
            return NotFound("Termin ne obstaja.");

        if (termin.ZdravnikId != zdravnik.Id)
            return StatusCode(StatusCodes.Status403Forbidden, "Tega termina ne vodite.");

        var seznam = await _db.Darovanja
            .Where(d => d.TerminId == id && d.Status != StatusiDarovanja.Preklicano)
            .OrderBy(d => d.Krvodajalec.Priimek).ThenBy(d => d.Krvodajalec.Ime)
            .Select(d => new RezervacijaPregledDto(d.Id, d.KrvodajalecId, d.Krvodajalec.Ime,
                d.Krvodajalec.Priimek, d.Krvodajalec.KrvnaSkupina, d.Status, d.PotrjenoOb != null, d.PotrjenoOb))
            .ToListAsync();

        return Ok(seznam);
    }
}