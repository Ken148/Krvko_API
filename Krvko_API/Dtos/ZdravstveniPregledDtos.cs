using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

// #20 Vnos zdravstvenega pregleda (zdravnik)
public record ZdravstveniPregledVnosDto(
    [Required(ErrorMessage = "Rezultat pregleda (primeren / neprimeren) je obvezen.")]
    bool? Primeren,

    [Range(50, 250, ErrorMessage = "Hemoglobin mora biti med 50 in 250 g/L.")]
    decimal? Hemoglobin,

    [RegularExpression(@"^[0-9]{2,3}/[0-9]{2,3}$", ErrorMessage = "Krvni tlak mora biti v obliki 120/80.")]
    string? KrvniTlak,

    [Range(30, 300, ErrorMessage = "Teža mora biti med 30 in 300 kg.")]
    decimal? TezaKg,

    // Pri rezultatu "neprimeren" je razlog obvezen (preverimo v controllerju)
    [MaxLength(500)]
    string? Opombe);

// #20 Kar API vrne o shranjenem pregledu
public record ZdravstveniPregledDto(
    int Id,
    int DarovanjeId,
    int KrvodajalecId,
    int ZdravnikId,
    decimal? Hemoglobin,
    string? KrvniTlak,
    decimal? TezaKg,
    bool Primeren,
    string? Opombe,
    DateTime IzvedenOb);