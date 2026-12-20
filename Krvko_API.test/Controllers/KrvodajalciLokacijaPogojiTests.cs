using Krvko_API.Controllers;
using Krvko_API.Data;
using Krvko_API.Dtos;
using Microsoft.EntityFrameworkCore;
using Models;
using static Krvko_API.test.Pomoc.TestnaPomoc;

namespace Krvko_API.test.Controllers;

// Enotski testi za #11 Izbira lokacije darovanja in #15 Preverjanje pogojev za darovanje
[TestClass]
public class KrvodajalciLokacijaPogojiTests
{
	private KrvkoDbContext _db = null!;
	private KrvodajalciController _controller = null!;
	private Zdravnik? _zdravnik;
	private LokacijaDarovanja? _lokacija;

	[TestInitialize]
	public void Priprava()
	{
		_db = UstvariBazo();
		_controller = Pripravi(new KrvodajalciController(_db));
		_zdravnik = null;
		_lokacija = null;
	}

	[TestCleanup]
	public void Pospravljanje() => _db.Dispose();

	// ---------- pomožne funkcije ----------

	private static DateOnly Danes => DateOnly.FromDateTime(DateTime.UtcNow);

	// Datum rojstva, pri katerem ima oseba danes natanko 'starost' dopolnjenih let
	private static DateOnly Rojen(int starost) => Danes.AddYears(-starost).AddDays(-1);

	private Krvodajalec NovKrvodajalec(string spol = "M", DateOnly? rojen = null)
	{
		var k = DodajKrvodajalca(_db, email: "ana@krvko.si");
		k.Spol = spol;
		k.DatumRojstva = rojen ?? Rojen(30);
		_db.SaveChanges();
		return k;
	}

	private void DodajDarovanje(Krvodajalec k, DateTime cas, string status)
	{
		_zdravnik ??= DodajZdravnika(_db);
		_lokacija ??= DodajLokacijo(_db);

		var termin = new Termin
		{
			ZdravnikId = _zdravnik.Id,
			LokacijaDarovanjaId = _lokacija.Id,
			DatumCasDogodka = cas,
			ProstaMesta = 1
		};
		_db.Termini.Add(termin);
		_db.SaveChanges();

		_db.Darovanja.Add(new Darovanje { KrvodajalecId = k.Id, TerminId = termin.Id, Status = status });
		_db.SaveChanges();
	}

	// ---------- #11 Izbira lokacije ----------

	[TestMethod]
	public async Task Test_IzberiLokacijo_AktivnaLokacija_VrneNoContentInShraniIzbiro()
	{
		var k = NovKrvodajalec();
		var lokacija = DodajLokacijo(_db);

		var rezultat = await _controller.IzberiLokacijo(k.Id, new IzbiraLokacijeDto(lokacija.Id));

		Assert.AreEqual(204, Status(rezultat));
		Assert.AreEqual(lokacija.Id, (await _db.Krvodajalci.FindAsync(k.Id))!.LokacijaDarovanjaId);
	}

	[TestMethod]
	public async Task Test_IzberiLokacijo_SpremembaIzbrane_ZamenjaLokacijo()
	{
		var k = NovKrvodajalec();
		var a = DodajLokacijo(_db, "Lokacija A", "MestoA");
		var b = DodajLokacijo(_db, "Lokacija B", "MestoB");
		await _controller.IzberiLokacijo(k.Id, new IzbiraLokacijeDto(a.Id));

		var rezultat = await _controller.IzberiLokacijo(k.Id, new IzbiraLokacijeDto(b.Id));

		Assert.AreEqual(204, Status(rezultat));
		Assert.AreEqual(b.Id, (await _db.Krvodajalci.FindAsync(k.Id))!.LokacijaDarovanjaId);
	}

	[TestMethod]
	public async Task Test_IzberiLokacijo_NeaktivnaLokacija_VrneBadRequestInNeSpremeniIzbire()
	{
		var k = NovKrvodajalec();
		var lokacija = DodajLokacijo(_db);
		lokacija.Aktivna = false;
		_db.SaveChanges();

		var rezultat = await _controller.IzberiLokacijo(k.Id, new IzbiraLokacijeDto(lokacija.Id));

		Assert.AreEqual(400, Status(rezultat));
		Assert.IsNull((await _db.Krvodajalci.FindAsync(k.Id))!.LokacijaDarovanjaId);
	}

	[TestMethod]
	public async Task Test_IzberiLokacijo_NeobstojecaLokacija_VrneBadRequest()
	{
		var k = NovKrvodajalec();

		var rezultat = await _controller.IzberiLokacijo(k.Id, new IzbiraLokacijeDto(999));

		Assert.AreEqual(400, Status(rezultat));
	}

	[TestMethod]
	public async Task Test_IzberiLokacijo_NeobstojecKrvodajalec_VrneNotFound()
	{
		var lokacija = DodajLokacijo(_db);

		var rezultat = await _controller.IzberiLokacijo(999, new IzbiraLokacijeDto(lokacija.Id));

		Assert.AreEqual(404, Status(rezultat));
	}

	// ---------- #11 Prikaz izbrane lokacije ----------

	[TestMethod]
	public async Task Test_GetIzbranoLokacijo_IzbranaLokacija_VrneOk()
	{
		var k = NovKrvodajalec();
		var lokacija = DodajLokacijo(_db);
		await _controller.IzberiLokacijo(k.Id, new IzbiraLokacijeDto(lokacija.Id));

		var rezultat = await _controller.GetIzbranoLokacijo(k.Id);

		Assert.AreEqual(200, Status(rezultat));
		Assert.AreEqual(lokacija.Id, Vsebina(rezultat).Id);
		Assert.AreEqual(lokacija.Naziv, Vsebina(rezultat).Naziv);
	}

	[TestMethod]
	public async Task Test_GetIzbranoLokacijo_BrezIzbire_VrneNotFound()
	{
		var k = NovKrvodajalec();

		Assert.AreEqual(404, Status(await _controller.GetIzbranoLokacijo(k.Id)));
	}

	[TestMethod]
	public async Task Test_GetIzbranoLokacijo_NeobstojecKrvodajalec_VrneNotFound()
	{
		Assert.AreEqual(404, Status(await _controller.GetIzbranoLokacijo(999)));
	}

	// ---------- #15 Pogoji za darovanje ----------

	[TestMethod]
	public async Task Test_PreveriPogoje_NeobstojecKrvodajalec_VrneNotFound()
	{
		Assert.AreEqual(404, Status(await _controller.PreveriPogoje(999)));
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_BrezPrejsnjihDarovanj_Izpolnjuje()
	{
		var k = NovKrvodajalec();

		var rezultat = await _controller.PreveriPogoje(k.Id);

		Assert.AreEqual(200, Status(rezultat));
		var dto = Vsebina(rezultat);
		Assert.IsTrue(dto.Izpolnjuje);
		Assert.AreEqual(0, dto.Razlogi.Count);
		Assert.IsNull(dto.ZadnjeDarovanje);
		Assert.IsNull(dto.NaslednjeDarovanjeOd);
		Assert.AreEqual(30, dto.Starost);
	}

	[TestMethod]
	[DataRow(17, false)]   // premlad
	[DataRow(18, true)]    // spodnja meja
	[DataRow(65, true)]    // zgornja meja
	[DataRow(66, false)]   // prestar
	public async Task Test_PreveriPogoje_StarostMeje_PravilnoOcenjeno(int starost, bool pricakovano)
	{
		var k = NovKrvodajalec(rojen: Rojen(starost));

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.AreEqual(starost, dto.Starost);
		Assert.AreEqual(pricakovano, dto.Izpolnjuje);
		Assert.AreEqual(pricakovano ? 0 : 1, dto.Razlogi.Count);
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_RojstniDanSeNiBil_StarostJeZaEnoManjsa()
	{
		// 30 let minus en dan: rojstni dan letos še ni bil → star je 29
		var k = NovKrvodajalec(rojen: Danes.AddYears(-30).AddDays(1));

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.AreEqual(29, dto.Starost);
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_MoskiZadostenRazmik_Izpolnjuje()
	{
		var k = NovKrvodajalec("M");
		var zadnje = DateTime.UtcNow.AddMonths(-3).AddDays(-1);
		DodajDarovanje(k, zadnje, StatusiDarovanja.Opravljeno);

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.IsTrue(dto.Izpolnjuje);
		Assert.AreEqual(zadnje, dto.ZadnjeDarovanje);
		Assert.AreEqual(zadnje.AddMonths(3), dto.NaslednjeDarovanjeOd);
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_MoskiPremajhenRazmik_NeIzpolnjuje()
	{
		var k = NovKrvodajalec("M");
		var zadnje = DateTime.UtcNow.AddMonths(-2);
		DodajDarovanje(k, zadnje, StatusiDarovanja.Opravljeno);

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.IsFalse(dto.Izpolnjuje);
		Assert.AreEqual(1, dto.Razlogi.Count);
		Assert.AreEqual(zadnje.AddMonths(3), dto.NaslednjeDarovanjeOd);
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_ZenskaPotrebujeStiriMesece()
	{
		var k = NovKrvodajalec("Z");
		// 3 mesece in pol: za žensko premalo (4 mesece), za moškega bi bilo dovolj
		DodajDarovanje(k, DateTime.UtcNow.AddMonths(-3).AddDays(-15), StatusiDarovanja.Opravljeno);

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.IsFalse(dto.Izpolnjuje);
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_ZenskaZadostenRazmik_Izpolnjuje()
	{
		var k = NovKrvodajalec("Z");
		var zadnje = DateTime.UtcNow.AddMonths(-4).AddDays(-1);
		DodajDarovanje(k, zadnje, StatusiDarovanja.Opravljeno);

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.IsTrue(dto.Izpolnjuje);
		Assert.AreEqual(zadnje.AddMonths(4), dto.NaslednjeDarovanjeOd);
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_RezerviranoInPreklicanoDarovanje_SeNeSteje()
	{
		var k = NovKrvodajalec("M");
		DodajDarovanje(k, DateTime.UtcNow.AddDays(-5), StatusiDarovanja.Rezervirano);
		DodajDarovanje(k, DateTime.UtcNow.AddDays(-3), StatusiDarovanja.Preklicano);

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.IsTrue(dto.Izpolnjuje);
		Assert.IsNull(dto.ZadnjeDarovanje);
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_VecOpravljenihDarovanj_UporabiNajnovejse()
	{
		var k = NovKrvodajalec("M");
		var staro = DateTime.UtcNow.AddYears(-2);
		var novo = DateTime.UtcNow.AddMonths(-1);
		DodajDarovanje(k, staro, StatusiDarovanja.Opravljeno);
		DodajDarovanje(k, novo, StatusiDarovanja.Opravljeno);

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.AreEqual(novo, dto.ZadnjeDarovanje);
		Assert.IsFalse(dto.Izpolnjuje);
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_StarostInRazmikNeUstrezata_VrneDvaRazloga()
	{
		var k = NovKrvodajalec("M", Rojen(70));
		DodajDarovanje(k, DateTime.UtcNow.AddMonths(-1), StatusiDarovanja.Opravljeno);

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.IsFalse(dto.Izpolnjuje);
		Assert.AreEqual(2, dto.Razlogi.Count);
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_RocnoZapisanoDarovanje_SeUposteva()
	{
		// Darovanje, zapisano prek #21 (brez termina, samo datum_darovanja) pred 10 dnevi
		var k = NovKrvodajalec("M");
		var datum = Danes.AddDays(-10);
		_db.Darovanja.Add(new Darovanje
		{
			KrvodajalecId = k.Id,
			DatumDarovanja = datum,
			Status = StatusiDarovanja.Opravljeno
		});
		await _db.SaveChangesAsync();

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.IsFalse(dto.Izpolnjuje);   // premajhen razmik
		Assert.AreEqual(datum.ToDateTime(TimeOnly.MinValue), dto.ZadnjeDarovanje);
	}

	[TestMethod]
	public async Task Test_PreveriPogoje_RocnoZapisanoStaroDarovanje_Izpolnjuje()
	{
		// Darovanje, zapisano prek #21 pred 200 dnevi – razmik je zadosten
		var k = NovKrvodajalec("M");
		_db.Darovanja.Add(new Darovanje
		{
			KrvodajalecId = k.Id,
			DatumDarovanja = Danes.AddDays(-200),
			Status = StatusiDarovanja.Opravljeno
		});
		await _db.SaveChangesAsync();

		var dto = Vsebina(await _controller.PreveriPogoje(k.Id));

		Assert.IsTrue(dto.Izpolnjuje);
		Assert.IsNotNull(dto.ZadnjeDarovanje);
	}
}
