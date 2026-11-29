using Krvko_API.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// ---------- Baza ----------
// Connection string preberemo iz appsettings.Development.json (lokalno)
// oz. iz nastavitev Azure Web Appa (v oblaku, ko bo baza tam).
var connectionString = builder.Configuration.GetConnectionString("KrvkoDb");

// Registriramo DbContext: ASP.NET ga bo sam ustvaril in podal vsakemu controllerju,
// ki ga zahteva v konstruktorju (dependency injection).
// Verzijo MySQL napišemo fiksno, ker bi samodejno zaznavanje ob zagonu
// klicalo bazo – in če je ni (npr. v Azure), bi se aplikacija sesula.
builder.Services.AddDbContext<KrvkoDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 4, 0))));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
