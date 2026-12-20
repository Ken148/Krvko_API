using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Models;

[Table("Obvestilo")]
public class Obvestilo
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    // NOVO: besedilo obvestila (npr. "Zdravnik za vaš termin je bil zamenjan")
    [Required, MaxLength(500)]
    [Column("vsebina")]
    public string Vsebina { get; set; } = string.Empty;

    [Column("prebrano")]
    public bool Prebrano { get; set; }

    [Column("poslano_ob")]
    public DateTime PoslanoOb { get; set; }

    // SPREMENJENO: int? – nujni vpoklic (#26) ni vezan na noben termin
    [Column("TK_Termin")]
    public int? TerminId { get; set; }

    [Column("TK_Uporabnik")]
    public int UporabnikId { get; set; }

    [Column("TK_Nujni_vpoklic")]
    public int? NujniVpoklicId { get; set; }

    [ForeignKey(nameof(NujniVpoklicId))]
    public NujniVpoklic? NujniVpoklic { get; set; }

    [ForeignKey(nameof(TerminId))]
    public Termin? Termin { get; set; }

    [ForeignKey(nameof(UporabnikId))]
    public Uporabnik Uporabnik { get; set; } = null!;
}
