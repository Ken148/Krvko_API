using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

// #4 Sprememba e-pošte – za varnost zahtevamo še trenutno geslo
public record SpremembaEmailDto(
    [Required(ErrorMessage = "Nova e-pošta je obvezna."), EmailAddress(ErrorMessage = "E-pošta ni veljavna."), MaxLength(100)]
    string NovEmail,

    [Required(ErrorMessage = "Za spremembo e-pošte vnesi trenutno geslo.")]
    string Geslo
);

// Kar API vrne o uporabniku (brez gesla!)
public record UporabnikDto(int Id, string Email, bool Aktiven, DateTime UstvarjenOb);
