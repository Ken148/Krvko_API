using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Models;

[Table("Krvodajalec")]
public class Krvodajalec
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

    // SPREMENJENO: krvna skupina je lahko prazna (null) – krvodajalec je ob registraciji
    // morda še ne pozna, vnese jo pozneje (#3 Izbira/vnos krvne skupine)
    [Column("krvna_skupina", TypeName = "enum('A+','A-','B+','B-','AB+','AB-','0+','0-')")]
    public string? KrvnaSkupina { get; set; }

    [Required, MaxLength(20)]
    [Column("telefon")]
    public string Telefon { get; set; } = string.Empty;

    // NOVO: spol in datum rojstva rabimo za pogoje darovanja (#15) in timer (#25):
    // moški lahko darujejo na 3 mesece, ženske na 4 mesece, starost 18–65 let
    [Required]
    [Column("spol", TypeName = "enum('M','Z')")]
    public string Spol { get; set; } = string.Empty;

    [Column("datum_rojstva")]
    public DateOnly DatumRojstva { get; set; }

    [Column("TK_Uporabnik")]
    public int UporabnikId { get; set; }

    // #11 – privzeta lokacija darovanja
    [Column("TK_Lokacija_darovanja")]
    public int? LokacijaDarovanjaId { get; set; }

    [ForeignKey(nameof(LokacijaDarovanjaId))]
    public LokacijaDarovanja? LokacijaDarovanja { get; set; }

    [ForeignKey(nameof(UporabnikId))]
    public Uporabnik Uporabnik { get; set; } = null!;

    public ICollection<Darovanje> Darovanja { get; set; } = new List<Darovanje>();
}
