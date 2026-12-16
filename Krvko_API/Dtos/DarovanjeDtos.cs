using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

public record DarovanjeZapisDto(
    [Required(ErrorMessage = "Datum darovanja je obvezen.")]
    DateOnly? Datum,

    [Required(ErrorMessage = "Lokacija je obvezna.")]
    int? LokacijaId
);

public record NaslednjeDarovanjeDto(
    int KrvodajalecId,
    DateOnly? ZadnjeDarovanje,
    DateOnly? NaslednjeMozno,
    bool LahkoDaruje,
    int PreostaliDnevi,
    long PreostaleSekunde
);

public record DarovanjeDto(
    int Id,
    int KrvodajalecId,
    DateOnly Datum,
    int? LokacijaId,
    string? Lokacija,
    string Status,
    int? TerminId
);
