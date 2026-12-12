using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Models;

// NOVO: tabela za #20 Pregled in vnos zdravstvenega pregleda.
// Dodana že zdaj, da se shema baze pozneje ne spreminja.
[Table("Zdravstveni_pregled")]
public class ZdravstveniPregled
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("TK_Darovanje")]
    public int DarovanjeId { get; set; }

    [Column("TK_Zdravnik")]
    public int ZdravnikId { get; set; }

    [Column("hemoglobin", TypeName = "decimal(4,1)")]
    public decimal? Hemoglobin { get; set; }      // g/L

    [MaxLength(20)]
    [Column("krvni_tlak")]
    public string? KrvniTlak { get; set; }         // npr. "120/80"

    [Column("teza_kg", TypeName = "decimal(5,1)")]
    public decimal? TezaKg { get; set; }

    [Column("primeren")]
    public bool Primeren { get; set; }             // ali sme darovati

    [MaxLength(500)]
    [Column("opombe")]
    public string? Opombe { get; set; }

    [Column("izveden_ob")]
    public DateTime IzvedenOb { get; set; }

    [ForeignKey(nameof(DarovanjeId))]
    public Darovanje Darovanje { get; set; } = null!;

    [ForeignKey(nameof(ZdravnikId))]
    public Zdravnik Zdravnik { get; set; } = null!;
}
