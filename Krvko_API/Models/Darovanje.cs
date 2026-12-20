using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Models;

[Table("Darovanje")]
public class Darovanje
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("TK_Krvodajalec")]
    public int KrvodajalecId { get; set; }

    [Column("TK_Termin")]
    public int? TerminId { get; set; }

    [Column("datum_darovanja")]
    public DateOnly? DatumDarovanja { get; set; }

    [Column("TK_Lokacija_darovanja")]
    public int? LokacijaDarovanjaId { get; set; }

    [Required]
    [Column("status", TypeName = "enum('rezervirano','opravljeno','preklicano')")]
    public string Status { get; set; } = StatusiDarovanja.Rezervirano;

    // SPREMENJENO: DateTime? – rezervirano darovanje še nima izdanega potrdila
    // #19 Zdravnik je rezervacijo potrdil (null = še ni potrjena)
    [Column("potrjeno_ob")]
    public DateTime? PotrjenoOb { get; set; }

    // SPREMENJENO: DateTime? – rezervirano darovanje še nima izdanega potrdila
    [Column("potrdilo_izdano_ob")]
    public DateTime? PotrdiloIzdanoOb { get; set; }

    [Column("potrdil_zdravnik")]
    public int? PotrdilZdravnikId { get; set; }

    [ForeignKey(nameof(KrvodajalecId))]
    public Krvodajalec Krvodajalec { get; set; } = null!;

    [ForeignKey(nameof(TerminId))]
    public Termin? Termin { get; set; }

    [ForeignKey(nameof(LokacijaDarovanjaId))]
    public LokacijaDarovanja? LokacijaDarovanja { get; set; }

    [ForeignKey(nameof(PotrdilZdravnikId))]
    public Zdravnik? PotrdilZdravnik { get; set; }

    // NOVO: zdravstveni pregled pred darovanjem (#20), največ eden na darovanje
    public ZdravstveniPregled? ZdravstveniPregled { get; set; }
}
