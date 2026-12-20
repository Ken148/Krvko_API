using System.ComponentModel.DataAnnotations;

namespace Krvko_API.Dtos;

public record ZamenjavaZdravnikaDto(
    [Required(ErrorMessage = "Zdravnik je obvezen.")] int? ZdravnikId);

public record ZamenjavaZdravnikaRezultatDto(int TerminId, int ZdravnikId, string Zdravnik, int ObvescenihKrvodajalcev);
