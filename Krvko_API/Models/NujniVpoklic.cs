using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Models;

[Table("Nujni_vpoklic")]
public class NujniVpoklic
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Required, MaxLength(3)]
    [Column("krvna_skupina")]
    public string KrvnaSkupina { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    [Column("sporocilo")]
    public string Sporocilo { get; set; } = string.Empty;

    [Column("ustvarjen_ob")]
    public DateTime UstvarjenOb { get; set; }

    [Column("zakljucen_ob")]
    public DateTime? ZakljucenOb { get; set; }

    [NotMapped]
    public bool Aktiven => ZakljucenOb == null;

    public ICollection<Obvestilo> Obvestila { get; set; } = new List<Obvestilo>();
}
