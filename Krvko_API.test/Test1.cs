using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Net;

namespace Krvko_API.tst
{
    // Integracijski test: zažene celoten API v pomnilniku (WebApplicationFactory)
    // in nanj pošlje pravo HTTP zahtevo.
    [TestClass]
    public class Test1
    {
        private static WebApplicationFactory<Program> _factory = null!;
        private static HttpClient _client = null!;

        [ClassInitialize]
        public static void Init(TestContext context)
        {
            // V testnem okolju (lokalno in v cevovodu, korak "test") MySQL baze ni.
            // Zato API-ju povemo, naj ob zagonu preskoči migracijo, in mu damo
            // "lažni" connection string – ta test baze sploh ne uporablja.
            Environment.SetEnvironmentVariable("PreskociMigracije", "true");
            Environment.SetEnvironmentVariable("ConnectionStrings__KrvkoDb",
                "Server=localhost;Port=3306;Database=test;User=test;Password=test;");
            // API ob zagonu zahteva ključ za žetone (JWT) – za test damo testnega
            Environment.SetEnvironmentVariable("Jwt__Kljuc", "testni-kljuc-za-integracijski-test-1234567890");

            _factory = new WebApplicationFactory<Program>();
            _client = _factory.CreateClient();
        }

        [ClassCleanup]
        public static void Cleanup()
        {
            _client.Dispose();
            _factory.Dispose();
        }

        [TestMethod]
        public async Task TestMethod1()
        {
            var response = await _client.GetAsync("/WeatherForecast");
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
