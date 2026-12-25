using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Hytte.Kjeller.Tester
{
    /// <summary>Etterligner det spillet bruker av Firestore, med de samme kravene som Firebase/firestore.rules.</summary>
    class LiksomFirestore : INett
    {
        class Dok { public JObject felt; public string oppdatert; }

        readonly Dictionary<string, Dok> dok = new Dictionary<string, Dok>();
        int tid;
        public int kall, spurteDokumenter;
        /// <summary>Kjøres én gang rett før neste lagring behandles.</summary>
        public Action forLagring;
        /// <summary>Lagringen går bra, men svaret kommer aldri fram.</summary>
        public bool mistSvaret;
        public bool utenNett;

        public Task<Nettsvar> SendAsync(string metode, string adresse, string kropp = null, string token = null, string innhold = "")
        {
            kall++;
            if (utenNett) return Svar(0, "");
            if (token != "token") return Svar(403, "{}");
            if (adresse.EndsWith("/samling/tilstand")) return Tilstand();
            if (adresse.EndsWith(":runQuery")) return Sporring(Les(kropp));
            Action f = forLagring;
            forLagring = null;
            f?.Invoke();
            Task<Nettsvar> svar = Lagre((JArray)Les(kropp)["writes"]);
            if (!mistSvaret) return svar;
            mistSvaret = false;
            return Svar(0, "");
        }

        static JObject Les(string s) => JsonConvert.DeserializeObject<JObject>(s, new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });
        static Task<Nettsvar> Svar(int kode, string tekst) => Task.FromResult(new Nettsvar { kode = kode, tekst = tekst });
        static long Tall(JObject felt, string navn) => long.Parse((string)felt[navn]["integerValue"]);
        static JObject Ut(string navn, Dok d) => new JObject { ["name"] = navn, ["fields"] = d.felt, ["updateTime"] = d.oppdatert };

        Task<Nettsvar> Tilstand()
        {
            KeyValuePair<string, Dok> t = dok.FirstOrDefault(d => d.Key.EndsWith("/samling/tilstand"));
            return t.Key == null ? Svar(404, "{}") : Svar(200, Ut(t.Key, t.Value).ToString());
        }

        Task<Nettsvar> Sporring(JObject s)
        {
            string samling = (string)s.SelectToken("structuredQuery.from[0].collectionId");
            long etter = long.Parse((string)s.SelectToken("structuredQuery.where.fieldFilter.value.integerValue"));
            var treff = dok.Where(d => d.Key.Split('/').Reverse().Skip(1).First() == samling && Tall(d.Value.felt, "rev") > etter)
                .Select(d => new JObject { ["document"] = Ut(d.Key, d.Value), ["readTime"] = "x" }).ToList();
            spurteDokumenter += treff.Count;
            if (treff.Count == 0) treff.Add(new JObject { ["readTime"] = "x" });
            return Svar(200, new JArray(treff).ToString());
        }

        Task<Nettsvar> Lagre(JArray skriv)
        {
            long gammel = dok.Where(d => d.Key.EndsWith("/samling/tilstand")).Select(d => Tall(d.Value.felt, "rev")).FirstOrDefault();
            foreach (JObject s in skriv)
            {
                string navn = (string)s["update"]["name"];
                var felt = (JObject)s["update"]["fields"];
                dok.TryGetValue(navn, out Dok fra);
                if ((bool?)s.SelectToken("currentDocument.exists") == false && fra != null) return Svar(409, "{}");
                string krav = (string)s.SelectToken("currentDocument.updateTime");
                if (krav != null && krav != fra?.oppdatert) return Svar(400, "{}");
                if (Tall(felt, "rev") != gammel + 1) return Svar(403, "{}");
                if (navn.Contains("/viner/") || navn.Contains("/flasker/"))
                {
                    if (Tall(felt, "versjon") != (fra == null ? 1 : Tall(fra.felt, "versjon") + 1)) return Svar(403, "{}");
                }
                else if (navn.Contains("/hendelser/") && (fra != null || (string)felt["lagretAv"]["stringValue"] != "uid")) return Svar(403, "{}");
            }
            string na = $"2026-12-24T18:00:00.{++tid:D6}Z";
            foreach (JObject s in skriv) dok[(string)s["update"]["name"]] = new Dok { felt = (JObject)s["update"]["fields"], oppdatert = na };
            return Svar(200, new JObject { ["writeResults"] = new JArray(skriv.Select(_ => new JObject { ["updateTime"] = na })) }.ToString());
        }
    }

    public class FirestoreTester
    {
        LiksomFirestore db;
        Vinsamling kari, ola;

        [SetUp]
        public void Klargjor()
        {
            db = new LiksomFirestore();
            kari = Apne("Kari");
            ola = Apne("Ola");
        }

        Vinsamling Apne(string hvem)
        {
            var s = new Vinsamling(new FirestoreVinlager(db, "p", () => Task.FromResult("token"), () => "uid"), () => hvem,
                () => new DateTime(2026, 12, 24, 18, 0, 0, DateTimeKind.Utc));
            Ok(s.HentAsync());
            return s;
        }

        static string Ok(Task<Resultat> t)
        {
            Resultat r = t.GetAwaiter().GetResult();
            Assert.IsTrue(r.Ok, r.Feil);
            return r.VinId;
        }

        static void Feiler(Task<Resultat> t, string del)
        {
            Resultat r = t.GetAwaiter().GetResult();
            Assert.IsFalse(r.Ok, "Skulle ha feilet");
            StringAssert.Contains(del, r.Feil);
        }

        static NyeFlasker Nye(int antall, params string[] plasser) =>
            new NyeFlasker { antall = antall, plasser = plasser.ToList(), kjopsdato = "2024-05-17", prisOre = 24990 };

        static Vin Eksempel(string navn = "Testvin") => new Vin { navn = navn, argang = 2019, druer = { "Nebbiolo", "Barbera" }, type = Vintype.Rodvin, notater = "Æ \"ø\" å\n2024-01-01T10:00:00Z" };

        [Test]
        public void AltKommerLiktTilbake()
        {
            Ok(kari.RegistrerVinAsync(Eksempel(), Nye(3, "rodvin_1_foran_1", "rodvin_2_foran_1")));
            Ok(kari.RegistrerVinAsync(new Vin { navn = "Uten noe" }, Nye(1)));
            Ok(kari.TaUtAsync(kari.FlaskePa("rodvin_2_foran_1").id, true, "Julaften"));
            Vinsamling ny = Apne("Per");
            Assert.AreEqual(kari.EksporterJson(), ny.EksporterJson().Replace("Per", "Kari"));
            Ok(ny.FlyttAsync(ny.FlaskePa("rodvin_1_foran_1").id, "rodvin_1_foran_2"));
        }

        [Test]
        public void AndreSerEndringenOgHenterBareDetNye()
        {
            Ok(kari.RegistrerVinAsync(Eksempel(), Nye(96, Plassregister.Alle.Where(p => p.Skap == "rodvin").Select(p => p.Id).ToArray())));
            int kall = 0;
            ola.Endret += () => kall++;
            Ok(ola.HentAsync());
            Assert.AreEqual(1, kall);
            Assert.IsFalse(ola.LedigePlasser().Any(p => p.Skap == "rodvin"));

            Ok(kari.TaUtAsync(kari.FlaskePa("rodvin_1_foran_1").id));
            db.spurteDokumenter = 0;
            Ok(ola.HentAsync());
            Assert.AreEqual(2, db.spurteDokumenter, "Én flaske og én hendelse");
            Assert.IsNull(ola.FlaskePa("rodvin_1_foran_1"));

            db.kall = 0;
            Ok(ola.HentAsync());
            Assert.AreEqual(1, db.kall, "Uten endringer skal bare løpenummeret leses");
            Assert.AreEqual(2, kall);
        }

        [Test]
        public void EndringerSomIkkeKolliderer_GarBeggeInn()
        {
            Ok(kari.RegistrerVinAsync(Eksempel(), Nye(2)));
            Ok(ola.HentAsync());
            string a = kari.UtenPlass[0].id, b = kari.UtenPlass[1].id;
            Ok(kari.FlyttAsync(a, "rodvin_2_foran_1"));
            Ok(ola.FlyttAsync(b, "rodvin_2_foran_2"));
            Assert.AreEqual(a, ola.FlaskePa("rodvin_2_foran_1").id, "Ola skal også få med seg det Kari gjorde");
        }

        [Test]
        public void SammePlassSamtidigStoppes()
        {
            Ok(kari.RegistrerVinAsync(Eksempel(), Nye(2)));
            Ok(ola.HentAsync());
            string a = kari.UtenPlass[0].id, b = kari.UtenPlass[1].id;
            db.forLagring = () => Ok(kari.FlyttAsync(a, "rodvin_2_foran_1"));
            Feiler(ola.FlyttAsync(b, "rodvin_2_foran_1"), "opptatt");
            Assert.AreEqual(a, ola.FlaskePa("rodvin_2_foran_1").id);
            Assert.AreEqual(1, Apne("Per").UtenPlass.Count);
        }

        [Test]
        public void SammeFlaskeKanIkkeDrikkesToGanger()
        {
            string id = Ok(kari.RegistrerVinAsync(Eksempel(), Nye(1)));
            Ok(ola.HentAsync());
            string f = kari.UtenPlass[0].id;
            Ok(kari.TaUtAsync(f));
            Feiler(ola.TaUtAsync(f), "endret av noen andre");
            Assert.AreEqual(1, Apne("Per").Historikk(id).Count(h => h.type == Hendelsestype.FlaskeTattUt));
        }

        [Test]
        public void ToForsteLagringerSamtidig()
        {
            db.forLagring = () => Ok(kari.RegistrerVinAsync(Eksempel("A"), Nye(1)));
            Ok(ola.RegistrerVinAsync(Eksempel("B"), Nye(1)));
            Assert.AreEqual(2, Apne("Per").Viner.Count);
        }

        [Test]
        public void TaptSvarGirIkkeDobbelLagring()
        {
            db.mistSvaret = true;
            Ok(kari.RegistrerVinAsync(Eksempel(), Nye(1)));
            Assert.AreEqual(1, Apne("Per").Viner.Count);
            Ok(kari.FlyttAsync(kari.UtenPlass[0].id, "rodvin_2_foran_1"));
        }

        [Test]
        public void UtenNettLagresIngenting()
        {
            Ok(kari.RegistrerVinAsync(Eksempel(), Nye(1)));
            db.utenNett = true;
            Feiler(kari.HentAsync(), "Ingen kontakt");
            Feiler(kari.FlyttAsync(kari.UtenPlass[0].id, "rodvin_2_foran_1"), "sjekk samlingen");
            Assert.AreEqual(1, kari.UtenPlass.Count);
            db.utenNett = false;
            Ok(kari.FlyttAsync(kari.UtenPlass[0].id, "rodvin_2_foran_1"));
        }

        [Test]
        public void FlaskerRyddesTilRiktigSkapISkyen()
        {
            string id = Ok(kari.RegistrerVinAsync(Eksempel(), Nye(20, kari.VelgPlasser(Vintype.Rodvin, 20).ToArray())));
            Vin v = kari.FinnVin(id);
            v.type = Vintype.Hvitvin;
            Ok(kari.RedigerVinAsync(v));
            db.forLagring = () => { Ok(ola.HentAsync()); Ok(ola.TaUtAsync(ola.FlaskePa("rodvin_1_foran_1").id)); };
            Feiler(kari.RyddSkapeneAsync(), "Prøv igjen");
            Ok(kari.RyddSkapeneAsync());
            Vinsamling per = Apne("Per");
            Assert.AreEqual(19, per.AntallPaHytta(id));
            Assert.AreEqual(19, per.FlaskerAv(id).Count(f => f.plass.StartsWith("svart_")));
        }

        [Test]
        public void SikkerhetskopiKanLesesInnISkyen()
        {
            Ok(kari.RegistrerVinAsync(Eksempel(), Nye(2, "rodvin_2_foran_1")));
            Ok(kari.TaUtAsync(kari.UtenPlass[0].id));
            db = new LiksomFirestore();
            Vinsamling ny = Apne("Per");
            Ok(ny.GjenopprettAsync(kari.EksporterJson()));
            Assert.AreEqual(4, Apne("Ola").Historikk().Count, "Vin, to flasker og ett uttak");
        }
    }

    public class InnloggingTester : INett
    {
        string sti;
        DateTime na;
        readonly List<string> kall = new List<string>();
        Nettsvar neste;

        [SetUp]
        public void Klargjor()
        {
            sti = Path.Combine(Path.GetTempPath(), "hytte_inn_" + Guid.NewGuid().ToString("N"), "innlogging.json");
            na = new DateTime(2026, 12, 24, 18, 0, 0, DateTimeKind.Utc);
            kall.Clear();
            neste = null;
        }

        [TearDown]
        public void Rydd()
        {
            if (Directory.Exists(Path.GetDirectoryName(sti))) Directory.Delete(Path.GetDirectoryName(sti), true);
        }

        public Task<Nettsvar> SendAsync(string metode, string adresse, string kropp = null, string token = null, string innhold = "")
        {
            kall.Add(adresse);
            if (neste != null) return Task.FromResult(neste);
            string tekst = adresse.Contains("signIn")
                ? "{\"idToken\":\"t1\",\"refreshToken\":\"f1\",\"expiresIn\":\"3600\",\"localId\":\"u\",\"email\":\"kari@example.com\"}"
                : adresse.Contains("securetoken") ? "{\"id_token\":\"t2\",\"refresh_token\":\"f2\",\"expires_in\":\"3600\"}" : "{}";
            return Task.FromResult(new Nettsvar { kode = 200, tekst = tekst });
        }

        FirebaseInnlogging Ny() => new FirebaseInnlogging(this, "n", sti, () => na);
        static T Vent<T>(Task<T> t) => t.GetAwaiter().GetResult();
        static void Vent(Task t) => t.GetAwaiter().GetResult();
        static Nettsvar Feil(string kode) => new Nettsvar { kode = 400, tekst = "{\"error\":{\"message\":\"" + kode + "\"}}" };

        [Test]
        public void InnloggingenHuskesUtenPassordet()
        {
            FirebaseInnlogging i = Ny();
            Vent(i.LoggInnAsync(" kari@example.com ", "hemmelig-passord"));
            Vent(i.SettNavnAsync(" Kari "));
            StringAssert.DoesNotContain("hemmelig", File.ReadAllText(sti));
            FirebaseInnlogging igjen = Ny();
            Assert.IsTrue(igjen.ErInnlogget);
            Assert.AreEqual("Kari", igjen.Navn);
            Assert.AreEqual("t2", Vent(igjen.TokenAsync()));
        }

        [Test]
        public void TokenFornyesForDetUtloper()
        {
            FirebaseInnlogging i = Ny();
            Vent(i.LoggInnAsync("a", "b"));
            Assert.AreEqual("t1", Vent(i.TokenAsync()));
            na = na.AddMinutes(56);
            Assert.AreEqual("t2", Vent(i.TokenAsync()));
            StringAssert.Contains("f2", File.ReadAllText(sti));
        }

        [Test]
        public void FeilPassordOgSlattAvBruker()
        {
            FirebaseInnlogging i = Ny();
            neste = Feil("INVALID_LOGIN_CREDENTIALS");
            StringAssert.Contains("Feil e-post eller passord", Assert.Throws<InnloggingsFeil>(() => Vent(i.LoggInnAsync("a", "b"))).Message);
            Assert.IsFalse(i.ErInnlogget);

            neste = null;
            Vent(i.LoggInnAsync("a", "b"));
            na = na.AddHours(2);
            neste = new Nettsvar();
            Assert.Throws<LagringsFeil>(() => Vent(i.TokenAsync()));
            Assert.IsTrue(i.ErInnlogget, "Nettbrudd skal ikke logge noen ut");
            neste = Feil("USER_DISABLED");
            Assert.Throws<InnloggingsFeil>(() => Vent(i.TokenAsync()));
            Assert.IsFalse(i.ErInnlogget);
            Assert.IsFalse(File.Exists(sti));
        }
    }
}
