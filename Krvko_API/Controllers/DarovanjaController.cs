using Krvko_API.Data;
using Krvko_API.Dtos;
using Krvko_API.Skupno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Controllers;

[ApiController]
[Route("api/krvodajalci/{krvodajalecId:int}/darovanja")]
[Authorize(Roles = Vloge.Krvodajalec + "," + Vloge.Admin)]
public class DarovanjaController : ControllerBase
{
    private readonly KrvkoDbContext _db;

    public DarovanjaController(KrvkoDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<DarovanjeDto>>> GetAll(int krvodajalecId)
    {
        var krvodajalec = await _db.Krvodajalci.FindAsync(krvodajalecId);
        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");

        if (!SmeDostopati(krvodajalec))
            return StatusCode(StatusCodes.Status403Forbidden, "Dostop je dovoljen samo do lastnih darovanj.");

        var zapisi = await _db.Darovanja
            .Where(d => d.KrvodajalecId == krvodajalecId)
            .Select(d => new
            {
                d.Id,
                d.DatumDarovanja,
                TerminCas = d.Termin != null ? d.Termin.DatumCasDogodka : (DateTime?)null,
                LokacijaId = d.LokacijaDarovanjaId ?? (d.Termin != null ? d.Termin.LokacijaDarovanjaId : (int?)null),
                Lokacija = d.LokacijaDarovanja != null ? d.LokacijaDarovanja.Naziv
                         : d.Termin != null ? d.Termin.LokacijaDarovanja.Naziv : null,
                d.Status,
                d.TerminId
            })
            .ToListAsync();

        var seznam = zapisi
            .Select(z => new DarovanjeDto(
                z.Id, krvodajalecId,
                z.DatumDarovanja ?? DateOnly.FromDateTime(z.TerminCas!.Value),
                z.LokacijaId, z.Lokacija, z.Status, z.TerminId))
            .OrderByDescending(d => d.Datum).ThenByDescending(d => d.Id)
            .ToList();

        return Ok(seznam);
    }

    [HttpPost]
    public async Task<ActionResult<DarovanjeDto>> Zapisi(int krvodajalecId, DarovanjeZapisDto dto)
    {
        var datum = dto.Datum!.Value;

        if (datum > Pomocniki.Danes())
            ModelState.AddModelError(nameof(dto.Datum), "Datum darovanja ne sme biti v prihodnosti.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var krvodajalec = await _db.Krvodajalci.FindAsync(krvodajalecId);
        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");

        if (!SmeDostopati(krvodajalec))
            return StatusCode(StatusCodes.Status403Forbidden, "Zapisati smeš samo svoje darovanje.");

        var lokacija = await _db.Lokacije.FindAsync(dto.LokacijaId!.Value);
        if (lokacija == null)
            return NotFound("Lokacija ne obstaja.");

        var zacetekDne = datum.ToDateTime(TimeOnly.MinValue);
        var konecDne = zacetekDne.AddDays(1);
        bool zeObstaja = await _db.Darovanja.AnyAsync(d =>
            d.KrvodajalecId == krvodajalecId &&
            d.Status != StatusiDarovanja.Preklicano &&
            (d.DatumDarovanja == datum ||
             (d.DatumDarovanja == null && d.Termin != null &&
              d.Termin.DatumCasDogodka >= zacetekDne && d.Termin.DatumCasDogodka < konecDne)));

        if (zeObstaja)
            return Conflict("Za ta dan je darovanje že zabeleženo.");

        var darovanje = new Darovanje
        {
            KrvodajalecId = krvodajalecId,
            DatumDarovanja = datum,
            LokacijaDarovanjaId = lokacija.Id,
            Status = StatusiDarovanja.Opravljeno
        };

        _db.Darovanja.Add(darovanje);
        await _db.SaveChangesAsync();

        var rezultat = new DarovanjeDto(darovanje.Id, krvodajalecId, datum,
            lokacija.Id, lokacija.Naziv, darovanje.Status, null);

        return CreatedAtAction(nameof(GetAll), new { krvodajalecId }, rezultat);
    }

    [HttpGet("~/api/krvodajalci/{krvodajalecId:int}/naslednje-darovanje")]
    public async Task<ActionResult<NaslednjeDarovanjeDto>> NaslednjeDarovanje(int krvodajalecId)
    {
        var krvodajalec = await _db.Krvodajalci.FindAsync(krvodajalecId);
        if (krvodajalec == null)
            return NotFound("Krvodajalec ne obstaja.");

        if (!SmeDostopati(krvodajalec))
            return StatusCode(StatusCodes.Status403Forbidden, "Dostop je dovoljen samo do lastnih podatkov.");

        var opravljena = await _db.Darovanja
            .Where(d => d.KrvodajalecId == krvodajalecId && d.Status == StatusiDarovanja.Opravljeno)
            .Select(d => new
            {
                d.DatumDarovanja,
                TerminCas = d.Termin != null ? d.Termin.DatumCasDogodka : (DateTime?)null
            })
            .ToListAsync();

        var datumi = opravljena
            .Where(z => z.DatumDarovanja != null || z.TerminCas != null)
            .Select(z => z.DatumDarovanja ?? DateOnly.FromDateTime(z.TerminCas!.Value))
            .ToList();

        if (datumi.Count == 0)
            return Ok(new NaslednjeDarovanjeDto(krvodajalecId, null, null, true, 0, 0));

        var zadnje = datumi.Max();
        var razmik = krvodajalec.Spol == "Z" ? Pravila.RazmikMeseciZenske : Pravila.RazmikMeseciMoski;
        var naslednje = zadnje.AddMonths(razmik);

        var zdaj = DateTime.UtcNow;
        var preostaleSekunde = (long)Math.Ceiling((naslednje.ToDateTime(TimeOnly.MinValue) - zdaj).TotalSeconds);
        if (preostaleSekunde < 0)
            preostaleSekunde = 0;

        var preostaliDnevi = Math.Max(0, naslednje.DayNumber - DateOnly.FromDateTime(zdaj).DayNumber);

        return Ok(new NaslednjeDarovanjeDto(krvodajalecId, zadnje, naslednje,
            preostaleSekunde == 0, preostaliDnevi, preostaleSekunde));
    }

    private bool SmeDostopati(Krvodajalec krvodajalec)
        => User.IsInRole(Vloge.Admin) || Pomocniki.IdUporabnika(User) == krvodajalec.UporabnikId;
}
