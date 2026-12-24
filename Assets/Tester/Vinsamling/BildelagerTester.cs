using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Hytte.Kjeller.Tester
{
    public class BildelagerTester : INett
    {
        string mappe, lagret;
        int kall;
        bool utenNett;

        [SetUp]
        public void Klargjor()
        {
            mappe = Path.Combine(Path.GetTempPath(), "hytte_bilder_" + Guid.NewGuid().ToString("N"));
            lagret = null;
            kall = 0;
            utenNett = false;
        }

        [TearDown]
        public void Rydd()
        {
            if (Directory.Exists(mappe)) Directory.Delete(mappe, true);
        }

        public Task<Nettsvar> SendAsync(string metode, string adresse, string kropp = null, string token = null, string innhold = "")
        {
            kall++;
            if (utenNett) return Task.FromResult(new Nettsvar());
            if (metode == "POST")
            {
                StringAssert.Contains("documentId=abc1", adresse);
                Assert.AreEqual("uid", (string)JObject.Parse(kropp).SelectToken("fields.lagretAv.stringValue"));
                lagret = kropp;
                return Task.FromResult(new Nettsvar { kode = 200, tekst = "{}" });
            }
            return Task.FromResult(lagret != null && adresse.EndsWith("/abc1") ? new Nettsvar { kode = 200, tekst = lagret } : new Nettsvar { kode = 404 });
        }

        FirestoreBildelager Ny(string maskin) => new FirestoreBildelager(this, "p", () => Task.FromResult("token"), () => "uid", Path.Combine(mappe, maskin));
        static T Vent<T>(Task<T> t) => t.GetAwaiter().GetResult();
        static void Vent(Task t) => t.GetAwaiter().GetResult();

        [Test]
        public void BildetHentesEnGangPerMaskin()
        {
            var jpg = new byte[] { 1, 2, 3, 250 };
            Vent(Ny("a").LagreAsync("abc1", jpg));
            CollectionAssert.AreEqual(jpg, Vent(Ny("b").HentAsync("abc1")));
            kall = 0;
            CollectionAssert.AreEqual(jpg, Vent(Ny("b").HentAsync("abc1")));
            Assert.AreEqual(0, kall);
            Assert.IsNull(Vent(Ny("b").HentAsync("finnesikke")));
        }

        [Test]
        public void ForStortUgyldigOgUtenNett()
        {
            Assert.Throws<LagringsFeil>(() => Vent(Ny("a").LagreAsync("abc1", new byte[FirestoreBildelager.MaksStorrelse + 1])));
            Assert.Throws<LagringsFeil>(() => Vent(Ny("a").HentAsync("../innlogging")));
            utenNett = true;
            Assert.Throws<LagringsFeil>(() => Vent(Ny("a").LagreAsync("abc1", new byte[3])));
            Assert.Throws<LagringsFeil>(() => Vent(Ny("a").HentAsync("abc1")));
        }
    }
}
