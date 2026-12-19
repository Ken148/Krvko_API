using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Models;

[Table("Zdravnik_lokacija")]
// #13 – povezava zdravnika z dovoljenimi lokacijami
public class ZdravnikLokacija
{
    [Column("TK_Zdravnik")]
    public int ZdravnikId { get; set; }

    [ForeignKey(nameof(ZdravnikId))]
    public Zdravnik Zdravnik { get; set; } = null!;

    [Column("TK_Lokacija_darovanja")]
    public int LokacijaDarovanjaId { get; set; }

    [ForeignKey(nameof(LokacijaDarovanjaId))]
    public LokacijaDarovanja LokacijaDarovanja { get; set; } = null!;
}
