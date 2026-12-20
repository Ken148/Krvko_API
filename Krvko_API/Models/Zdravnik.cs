using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Models;

[Table("Zdravnik")]
public class Zdravnik
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(50)]
    [Column("ime")]
    public string Ime { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    [Column("priimek")]
    public string Priimek { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    [Column("st_licence")]
    public string StLicence { get; set; } = string.Empty;

    [Column("TK_Uporabnik")]
    public int UporabnikId { get; set; }

    [ForeignKey(nameof(UporabnikId))]
    public Uporabnik Uporabnik { get; set; } = null!;

    // #13 – lokacije, na katerih sme zdravnik upravljati urnike
    [InverseProperty(nameof(ZdravnikLokacija.Zdravnik))]
    public ICollection<ZdravnikLokacija> ZdravnikLokacije { get; set; }
        = new List<ZdravnikLokacija>();

    public ICollection<Termin> Termini { get; set; } = new List<Termin>();

    public ICollection<Darovanje> PotrjenaDarovanja { get; set; } = new List<Darovanje>();

    // NOVO: zdravstveni pregledi, ki jih je opravil zdravnik (#20)
    public ICollection<ZdravstveniPregled> Pregledi { get; set; } = new List<ZdravstveniPregled>();
}