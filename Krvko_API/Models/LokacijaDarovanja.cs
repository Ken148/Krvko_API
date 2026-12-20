using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Models;

[Table("Lokacija_darovanja")]
public class LokacijaDarovanja
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(150)]
    [Column("naziv")]
    public string Naziv { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    [Column("naslov")]
    public string Naslov { get; set; } = string.Empty;

    // NOVO: mesto in regija za iskanje (#9) in filtriranje (#12)
    [Required, MaxLength(100)]
    [Column("mesto")]
    public string Mesto { get; set; } = string.Empty;

    [MaxLength(100)]
    [Column("regija")]
    public string? Regija { get; set; }

    [MaxLength(100)]
    [Column("prostor")]
    public string? Prostor { get; set; }

    // #11 – ali je lokacija na voljo za izbiro in rezervacije
    [Required]
    [Column("aktivna")]
    public bool Aktivna { get; set; } = true;

    public ICollection<Termin> Termini { get; set; } = new List<Termin>();
    public ICollection<Darovanje> Darovanja { get; set; } = new List<Darovanje>();
}
