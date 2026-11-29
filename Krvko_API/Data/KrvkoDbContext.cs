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

    // Tu povemo stvari, ki jih EF iz samih modelov ne more (zanesljivo) uganiti
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Dva uporabnika ne smeta imeti istega e-poštnega naslova
        modelBuilder.Entity<Uporabnik>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Relacije 1:1 – en Uporabnik ima največ enega Krvodajalca / Zdravnika / Admina.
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

        // Zdravnik, ki je potrdil darovanje (lahko je prazno).
        // Če zdravnika izbrišemo, darovanje ostane – polje se samo izprazni.
        modelBuilder.Entity<Darovanje>()
            .HasOne(d => d.PotrdilZdravnik).WithMany(z => z.PotrjenaDarovanja)
            .HasForeignKey(d => d.PotrdilZdravnikId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
