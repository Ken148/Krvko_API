using Microsoft.EntityFrameworkCore;
using Models;

namespace Krvko_API.Data;

// DbContext = "most" med C# kodo in bazo.
// Vsak DbSet predstavlja eno tabelo. Prek njih controllerji berejo in pišejo podatke.
// Iz tega razreda + modelov EF z migracijo ustvari tabele v bazi.
public class KrvkoDbContext : DbContext
{
    // Nastavitve (katera baza, connection string) dobi od zunaj – iz Program.cs
    public KrvkoDbContext(DbContextOptions<KrvkoDbContext> options) : base(options) { }

    public DbSet<Uporabnik> Uporabniki => Set<Uporabnik>();
    public DbSet<Krvodajalec> Krvodajalci => Set<Krvodajalec>();
    public DbSet<Zdravnik> Zdravniki => Set<Zdravnik>();
    public DbSet<Admin> Admini => Set<Admin>();
    public DbSet<LokacijaDarovanja> Lokacije => Set<LokacijaDarovanja>();
    public DbSet<Termin> Termini => Set<Termin>();
    public DbSet<Darovanje> Darovanja => Set<Darovanje>();
    public DbSet<Obvestilo> Obvestila => Set<Obvestilo>();
    public DbSet<ZdravstveniPregled> ZdravstveniPregledi => Set<ZdravstveniPregled>();
    public DbSet<ZdravnikLokacija> ZdravnikLokacije => Set<ZdravnikLokacija>();
    public DbSet<NujniVpoklic> NujniVpoklici => Set<NujniVpoklic>();

    // Tu povemo stvari, ki jih EF iz samih modelov ne more (zanesljivo) uganiti
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // ---------- Edinstvene vrednosti ----------
        // Dva uporabnika ne smeta imeti istega e-poštnega naslova
        modelBuilder.Entity<Uporabnik>().HasIndex(u => u.Email).IsUnique();

        // Dva zdravnika ne smeta imeti iste številke licence
        modelBuilder.Entity<Zdravnik>().HasIndex(z => z.StLicence).IsUnique();

        // ---------- Relacije 1:1 (Uporabnik ↔ vloga) ----------
        // En Uporabnik ima največ enega Krvodajalca / Zdravnika / Admina.
        // Tuji ključ (UporabnikId) je v tabeli vloge, ne v tabeli Uporabnik.
        modelBuilder.Entity<Uporabnik>()
            .HasOne(u => u.Krvodajalec).WithOne(k => k.Uporabnik)
            .HasForeignKey<Krvodajalec>(k => k.UporabnikId);

        modelBuilder.Entity<Uporabnik>()
            .HasOne(u => u.Zdravnik).WithOne(z => z.Uporabnik)
            .HasForeignKey<Zdravnik>(z => z.UporabnikId);

        modelBuilder.Entity<Uporabnik>()
            .HasOne(u => u.Admin).WithOne(a => a.Uporabnik)
            .HasForeignKey<Admin>(a => a.UporabnikId);

        // ---------- Zdravnik ----------
        // Zdravnika s termini ni mogoče izbrisati (Restrict), sicer bi baza
        // samodejno pobrisala vse njegove termine in darovanja.
        modelBuilder.Entity<Termin>()
            .HasOne(t => t.Zdravnik).WithMany(z => z.Termini)
            .HasForeignKey(t => t.ZdravnikId)
            .OnDelete(DeleteBehavior.Restrict);

        // Zdravnik, ki je potrdil darovanje (lahko je prazno).
        // Če zdravnika izbrišemo, darovanje ostane – polje se samo izprazni.
        modelBuilder.Entity<Darovanje>()
            .HasOne(d => d.PotrdilZdravnik).WithMany(z => z.PotrjenaDarovanja)
            .HasForeignKey(d => d.PotrdilZdravnikId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Darovanje>()
            .HasOne(d => d.LokacijaDarovanja).WithMany(l => l.Darovanja)
            .HasForeignKey(d => d.LokacijaDarovanjaId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Darovanje>()
            .HasIndex(d => new { d.KrvodajalecId, d.DatumDarovanja }).IsUnique();

        // ---------- Zdravstveni pregled ----------
        // Vsako darovanje ima največ en zdravstveni pregled (1:1)
        modelBuilder.Entity<Darovanje>()
            .HasOne(d => d.ZdravstveniPregled).WithOne(p => p.Darovanje)
            .HasForeignKey<ZdravstveniPregled>(p => p.DarovanjeId);

        modelBuilder.Entity<ZdravstveniPregled>()
            .HasOne(p => p.Zdravnik).WithMany(z => z.Pregledi)
            .HasForeignKey(p => p.ZdravnikId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---------- Obvestilo ----------
        // Obvestilo je lahko vezano na termin (ni nujno). Če termin izbrišemo, obvestilo ostane.
        modelBuilder.Entity<Obvestilo>()
            .HasOne(o => o.Termin).WithMany(t => t.Obvestila)
            .HasForeignKey(o => o.TerminId)
            .OnDelete(DeleteBehavior.SetNull);

        // ---------- Začetni podatki (seed) ----------
        // Te lokacije se vstavijo v bazo ob migraciji, da ima iskanje (#9) takoj kaj najti.
        modelBuilder.Entity<LokacijaDarovanja>().HasData(
            new LokacijaDarovanja
            {
                Id = 1,
                Naziv = "Zavod RS za transfuzijsko medicino",
                Naslov = "Šlajmerjeva ulica 6",
                Mesto = "Ljubljana",
                Regija = "Osrednjeslovenska",
                Prostor = "Pritličje",
                Aktivna = true
            },
            new LokacijaDarovanja
            {
                Id = 2,
                Naziv = "UKC Maribor – Center za transfuzijsko medicino",
                Naslov = "Ljubljanska ulica 5",
                Mesto = "Maribor",
                Regija = "Podravska",
                Prostor = "Stavba B, 1. nadstropje",
                Aktivna = true
            },
            new LokacijaDarovanja
            {
                Id = 3,
                Naziv = "Splošna bolnišnica Celje – Oddelek za transfuzijo",
                Naslov = "Oblakova ulica 5",
                Mesto = "Celje",
                Regija = "Savinjska",
                Prostor = null,
                Aktivna = true
            });

        // #11 – privzeta lokacija krvodajalca
        modelBuilder.Entity<Krvodajalec>()
            .HasOne(k => k.LokacijaDarovanja)
            .WithMany()
            .HasForeignKey(k => k.LokacijaDarovanjaId)
            .OnDelete(DeleteBehavior.SetNull);

        // #11 – nove lokacije so privzeto aktivne
        modelBuilder.Entity<LokacijaDarovanja>()
            .Property(l => l.Aktivna)
            .HasDefaultValue(true);

        // #13 – povezava zdravnikov in dovoljenih lokacij
        modelBuilder.Entity<ZdravnikLokacija>()
            .HasKey(zl => new { zl.ZdravnikId, zl.LokacijaDarovanjaId });

        modelBuilder.Entity<ZdravnikLokacija>()
            .HasOne(zl => zl.Zdravnik)
            .WithMany(z => z.ZdravnikLokacije)
            .HasForeignKey(zl => zl.ZdravnikId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ZdravnikLokacija>()
            .HasOne(zl => zl.LokacijaDarovanja)
            .WithMany()
            .HasForeignKey(zl => zl.LokacijaDarovanjaId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Obvestilo>()
            .HasOne(o => o.NujniVpoklic).WithMany(v => v.Obvestila)
            .HasForeignKey(o => o.NujniVpoklicId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
