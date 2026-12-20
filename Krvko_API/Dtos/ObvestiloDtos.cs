using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

public record ObvestiloDto(
    int Id,
    string Vsebina,
    bool Prebrano,
    DateTime PoslanoOb,
    int? TerminId,
    int? NujniVpoklicId = null
);

public record ObvestiloUstvariDto(
    [Required(ErrorMessage = "Uporabnik je obvezen.")]
    int? UporabnikId,

    [Required(ErrorMessage = "Vsebina obvestila je obvezna."), MaxLength(500)]
    string Vsebina
);
