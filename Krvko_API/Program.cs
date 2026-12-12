using Krvko_API.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Storitve ----------
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Connection string se prebere iz konfiguracije. Od kod, je odvisno od okolja:
//  - lokalno:            appsettings.Development.json (MySQL v Dockerju na vratih 3307)
//  - v cevovodu (CI):    okoljska spremenljivka ConnectionStrings__KrvkoDb (MySQL kontejner)
//  - v Azure:            nastavitev Web Appa ConnectionStrings__KrvkoDb (Azure MySQL)
// Koda je povsod enaka – spremeni se samo nastavitev. Gesla za Azure zato niso na GitHubu.
var connectionString = builder.Configuration.GetConnectionString("KrvkoDb")
    ?? throw new InvalidOperationException(
        "Manjka connection string 'KrvkoDb'. Nastavi ga v appsettings.Development.json ali kot okoljsko spremenljivko ConnectionStrings__KrvkoDb.");

// Registriramo DbContext: ASP.NET ga sam ustvari in poda vsakemu controllerju,
// ki ga zahteva v konstruktorju (dependency injection).
// Verzijo MySQL napišemo fiksno – samodejno zaznavanje bi ob zagonu klicalo bazo.
builder.Services.AddDbContext<KrvkoDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36))));

// V integracijskih testih (WebApplicationFactory) baze ni – tam migracijo preskočimo.
// Test to vklopi z okoljsko spremenljivko PreskociMigracije=true.
var preskociMigracije = builder.Configuration.GetValue<bool>("PreskociMigracije");

var app = builder.Build();

// ---------- Samodejna migracija ob zagonu ----------
// Ob vsakem zagonu aplikacija preveri, ali ima baza vse migracije, in manjkajoče izvede.
// Tako se tabele same ustvarijo (ali posodobijo) lokalno, v cevovodu in v Azure –
// nihče ne rabi ročno poganjati "dotnet ef database update".
// Ker se baza včasih zažene počasneje od aplikacije (npr. v cevovodu), poskusimo večkrat.
if (!preskociMigracije)
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<KrvkoDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        const int maxPoskusov = 10;

        for (int poskus = 1; ; poskus++)
        {
            try
            {
                db.Database.Migrate();
                logger.LogInformation("Baza je pripravljena (migracije izvedene).");
                break;
            }
            catch (Exception ex) when (poskus < maxPoskusov)
            {
                logger.LogWarning("Baza še ni dosegljiva (poskus {Poskus}/{Max}): {Napaka}",
                    poskus, maxPoskusov, ex.Message);
                Thread.Sleep(TimeSpan.FromSeconds(5));
            }
        }
    }
}

// ---------- Cevovod HTTP zahtev ----------
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

// Osnovni naslov ("/") – hiter preizkus, ali API teče (brskalnik, Azure, cevovod)
app.MapGet("/", () => Results.Ok(new { status = "Krvko API deluje" }));

app.MapControllers();

app.Run();

public partial class Program { }
