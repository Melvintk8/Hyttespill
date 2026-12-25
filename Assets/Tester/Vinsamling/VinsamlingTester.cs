using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Hytte.Kjeller.Tester
{
    public class VinsamlingTester
    {
        string mappe, sti;
        Vinsamling s;

        [SetUp]
        public void Klargjor()
        {
            mappe = Path.Combine(Path.GetTempPath(), "hytte_test_" + Guid.NewGuid().ToString("N"));
            sti = Path.Combine(mappe, "vinsamling.json");
            s = Apne("Kari");
        }

        [TearDown]
        public void Rydd()
        {
            if (Directory.Exists(mappe)) Directory.Delete(mappe, true);
        }

        Vinsamling Apne(string hvem)
        {
            var v = new Vinsamling(new FilVinlager(sti), () => hvem, () => new DateTime(2026, 12, 24, 18, 0, 0, DateTimeKind.Utc));
            Ok(v.HentAsync());
            return v;
        }

        static string Ok(Task<Resultat> t)
        {
            Resultat r = t.GetAwaiter().GetResult();
            Assert.IsTrue(r.Ok, r.Feil);
            return r.VinId;
        }

        static Resultat Feiler(Task<Resultat> t, string del)
        {
            Resultat r = t.GetAwaiter().GetResult();
            Assert.IsFalse(r.Ok, "Skulle ha feilet");
            StringAssert.Contains(del, r.Feil);
            return r;
        }

        static NyeFlasker Nye(int antall, params string[] plasser) => new NyeFlasker { antall = antall, plasser = plasser.ToList() };

        static Vin Eksempel(string navn = "Testvin", int argang = 2019) =>
            new Vin { navn = navn, produsent = "Testprodusent", argang = argang, land = "Italia", region = "Piemonte", druer = { "Nebbiolo" }, type = Vintype.Rodvin };

        // --- Plasser --------------------------------------------------------------------

        [Test]
        public void PlasseneErDeSammeSomI3DModellen()
        {
            var modell = new List<string>();
            // Skapene er like, og bruker samme modell
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Loftstue/Prefabs/Vinskap_svart.prefab");
            foreach (string skap in new[] { "rodvin", "svart" })
                modell.AddRange(prefab.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Plass_svart"))
                    .Select(t => skap + t.name.Substring("Plass_svart".Length)));
            Assert.AreEqual(192, modell.Count);
            CollectionAssert.AreEquivalent(modell, Plassregister.Alle.Select(p => p.Id));
        }

        [Test]
        public void NaboerErSideOmSideISammeLag()
        {
            Assert.IsTrue(Plassregister.ErNaboer("svart_1_foran_2", "svart_1_foran_3"));
            Assert.IsFalse(Plassregister.ErNaboer("svart_1_foran_2", "svart_1_bak_3"));
            Assert.IsFalse(Plassregister.ErNaboer("svart_7_foran_6", "svart_7_foran_7"));
            Assert.IsFalse(Plassregister.ErNaboer("svart_1_foran_6", "rodvin_1_foran_1"));
            CollectionAssert.AreEqual(new[] { "svart_1_foran_2" }, Plassregister.Naboer("svart_1_foran_1").Select(p => p.Id));
        }

        // --- Registrere -----------------------------------------------------------------

        [Test]
        public void RegistrertVinErDerNesteGang()
        {
            string id = Ok(s.RegistrerVinAsync(Eksempel(), new NyeFlasker { antall = 3, plasser = { "rodvin_1_foran_1", "rodvin_1_foran_2" }, kjopsdato = "2024-05-17", prisOre = 24990 }));

            Vinsamling igjen = Apne("Ola");
            Assert.AreEqual("Testvin", igjen.FinnVin(id).navn);
            CollectionAssert.AreEqual(new[] { "Nebbiolo" }, igjen.FinnVin(id).druer);
            Assert.AreEqual(3, igjen.AntallPaHytta(id));
            Assert.AreEqual(id, igjen.FlaskePa("rodvin_1_foran_2").vinId);
            Assert.AreEqual(24990, igjen.FlaskePa("rodvin_1_foran_2").prisOre);
            Assert.AreEqual(1, igjen.UtenPlass.Count);
            Assert.AreEqual("Kari", igjen.Historikk(id)[0].hvem);
        }

        [Test]
        public void DuplikatVarslesOgKanOverstyres()
        {
            string id = Ok(s.RegistrerVinAsync(Eksempel("Château Test"), Nye(1)));
            Resultat r = Feiler(s.RegistrerVinAsync(Eksempel(" chateau  TEST"), Nye(1)), "registrert fra før");
            Assert.AreEqual(id, r.Duplikater.Single().id);
            Assert.AreEqual(1, s.Viner.Count);

            Ok(s.RegistrerVinAsync(Eksempel("Château Test", 2020), Nye(1)));
            Ok(s.RegistrerVinAsync(Eksempel("Château Test"), Nye(1), true));
            Assert.AreEqual(3, s.Viner.Count);
        }

        [Test]
        public void UgyldigRegistreringLagrerIngenting()
        {
            Feiler(s.RegistrerVinAsync(Eksempel("  "), Nye(1)), "navn");
            Feiler(s.RegistrerVinAsync(Eksempel("A", 2027), Nye(1)), "Årgangen");
            Feiler(s.RegistrerVinAsync(Eksempel(), Nye(0)), "Antallet");
            Feiler(s.RegistrerVinAsync(Eksempel(), Nye(1, "rodvin_1_foran_1", "rodvin_1_foran_2")), "flere plasser");
            Feiler(s.RegistrerVinAsync(Eksempel(), Nye(2, "rodvin_1_foran_1", "rodvin_1_foran_1")), "opptatt");
            Feiler(s.RegistrerVinAsync(Eksempel(), Nye(1, "rodvin_9_foran_1")), "finnes ikke");
            Feiler(s.RegistrerVinAsync(Eksempel(), new NyeFlasker { kjopsdato = "17.05.2024" }), "Kjøpsdatoen");
            Feiler(s.RegistrerVinAsync(Eksempel(), new NyeFlasker { prisOre = -5 }), "Prisen");
            Assert.AreEqual(0, s.Viner.Count);
            Assert.IsFalse(File.Exists(sti));
        }

        [Test]
        public void VinKanRedigeresOgFaaFlereFlasker()
        {
            string id = Ok(s.RegistrerVinAsync(Eksempel(), Nye(1)));
            Vin v = s.FinnVin(id);
            v.notater = "Fra Kari sin bursdag";
            Assert.AreEqual("", s.FinnVin(id).notater, "En kopi skal ikke endre samlingen");
            Ok(s.RedigerVinAsync(v));
            Ok(s.LeggTilFlaskerAsync(id, Nye(2)));
            Flaske f = s.FlaskerAv(id)[0];
            f.prisOre = 19900;
            f.plass = "rodvin_1_foran_1";
            Ok(s.RedigerFlaskeAsync(f));

            Vinsamling igjen = Apne("Ola");
            Assert.AreEqual("Fra Kari sin bursdag", igjen.FinnVin(id).notater);
            Assert.AreEqual(3, igjen.AntallPaHytta(id));
            Assert.AreEqual(19900, igjen.FinnFlaske(f.id).prisOre);
            Assert.AreEqual("", igjen.FinnFlaske(f.id).plass, "Plass endres bare med FlyttAsync");
        }

        // --- Flytte og ta ut ------------------------------------------------------------

        [Test]
        public void FlaskeFlyttesBareTilLedigPlass()
        {
            string id = Ok(s.RegistrerVinAsync(Eksempel(), Nye(2, "rodvin_1_foran_1", "rodvin_1_foran_2")));
            string f = s.FlaskePa("rodvin_1_foran_1").id;
            Feiler(s.FlyttAsync(f, "rodvin_1_foran_2"), "opptatt");
            Ok(s.FlyttAsync(f, "rodvin_3_bak_6"));
            Assert.IsNull(s.FlaskePa("rodvin_1_foran_1"));
            Assert.AreEqual(f, s.FlaskePa("rodvin_3_bak_6").id);
            Hendelse h = s.Historikk(id)[0];
            Assert.AreEqual(Hendelsestype.FlaskeFlyttet, h.type);
            Assert.AreEqual("rodvin_1_foran_1", h.fraPlass);
            Assert.AreEqual("rodvin_3_bak_6", h.tilPlass);
        }

        [Test]
        public void BredFlaskeTarToPlasser()
        {
            Ok(s.RegistrerVinAsync(Eksempel(), Nye(2)));
            string bred = s.UtenPlass[0].id, annen = s.UtenPlass[1].id;
            Feiler(s.FlyttAsync(bred, "rodvin_1_foran_1", "rodvin_1_foran_3"), "ved siden av");
            Ok(s.FlyttAsync(bred, "rodvin_1_foran_1", "rodvin_1_foran_2"));
            Assert.AreEqual(bred, s.FlaskePa("rodvin_1_foran_2").id);
            Feiler(s.FlyttAsync(annen, "rodvin_1_foran_2"), "opptatt");
            Ok(s.FlyttAsync(bred, "rodvin_1_foran_2", "rodvin_1_foran_3"));
            Ok(s.FlyttAsync(annen, "rodvin_1_foran_1"));
        }

        [Test]
        public void OvreLagKreverFulltLagUnder()
        {
            string id = Ok(s.RegistrerVinAsync(Eksempel(), Nye(7, "rodvin_7_bak_1", "rodvin_7_bak_2", "rodvin_7_bak_3", "rodvin_7_bak_4", "rodvin_7_bak_5")));
            string f = s.UtenPlass[0].id;
            Feiler(s.FlyttAsync(f, "rodvin_7_bak_7"), "Laget under");
            Feiler(s.FlyttAsync(s.FlaskePa("rodvin_7_bak_1").id, "rodvin_7_bak_7"), "Laget under");
            Assert.IsFalse(s.LedigePlasser().Any(p => p.Lag == 2));
            Ok(s.FlyttAsync(f, "rodvin_7_bak_6"));
            Ok(s.FlyttAsync(s.UtenPlass[0].id, "rodvin_7_bak_7"));
            Assert.AreEqual(7, s.AntallPaHytta(id));
        }

        [Test]
        public void BeggeSkapeneKanFylles()
        {
            Vin hvit = Eksempel("Hvit");
            hvit.type = Vintype.Hvitvin;
            Ok(s.RegistrerVinAsync(Eksempel(), Nye(96, Plassregister.Alle.Where(p => p.Skap == "rodvin").Select(p => p.Id).ToArray())));
            Assert.AreEqual(0, s.VelgPlasser(Vintype.Rodvin, 1).Count);
            Ok(s.RegistrerVinAsync(hvit, Nye(96, s.VelgPlasser(Vintype.Hvitvin, 100).ToArray())));
            Assert.AreEqual(0, s.LedigePlasser().Count);
            Assert.AreEqual(0, Apne("Ola").LedigePlasser().Count);
        }

        [Test]
        public void FlaskeTasUtOgSettesTilbake()
        {
            string id = Ok(s.RegistrerVinAsync(Eksempel(), Nye(1, "rodvin_2_foran_4")));
            string f = s.FlaskePa("rodvin_2_foran_4").id;
            Ok(s.TaUtAsync(f, true, "Julaften"));
            Assert.AreEqual(0, s.AntallPaHytta(id));
            Assert.IsNull(s.FlaskePa("rodvin_2_foran_4"));
            Assert.AreEqual(Flaskestatus.Drukket, s.FinnFlaske(f).status);
            Assert.AreEqual("Julaften", s.Historikk(id)[0].notat);
            Feiler(s.TaUtAsync(f), "allerede");
            Feiler(s.FlyttAsync(f, "rodvin_2_foran_4"), "tatt ut");
            Ok(s.SettTilbakeAsync(f, "rodvin_2_foran_4"));
            Assert.AreEqual(1, Apne("Ola").AntallPaHytta(id));
        }

        // --- Rødvinsskap og hvitvinsskap -------------------------------------------------

        static Vin Av(Vintype type, string navn)
        {
            Vin v = Eksempel(navn);
            v.type = type;
            return v;
        }

        [Test]
        public void HverVintypeHarSittSkap()
        {
            Feiler(s.RegistrerVinAsync(Eksempel(), Nye(1, "svart_1_foran_1")), "Rødvin skal stå i rødvinsskapet");
            foreach (Vintype t in Enum.GetValues(typeof(Vintype)))
            {
                if (t == Vintype.Rodvin) continue;
                Feiler(s.RegistrerVinAsync(Av(t, t.ToString()), Nye(1, "rodvin_1_foran_1")), "bare for rødvin");
                Assert.AreEqual("svart_1_foran_1", s.VelgPlasser(t, 1).Single());
            }
            Ok(s.RegistrerVinAsync(Av(Vintype.Hvitvin, "Hvit"), Nye(1, "svart_1_foran_1")));
            Feiler(s.FlyttAsync(s.FlaskePa("svart_1_foran_1").id, "rodvin_1_foran_1"), "bare for rødvin");
            Feiler(s.FlyttAsync(s.FlaskePa("svart_1_foran_1").id, "samsung_1_1"), "finnes ikke");
            Assert.AreEqual(0, s.FeilPlassert.Count);
        }

        [Test]
        public void FlaskerFraFoerSkapbyttetFlyttesTilRiktigSkap()
        {
            // Slik samlingen kan ligge lagret fra da Samsung-skapet sto der: blandet i begge skapene
            var gammel = new Endringssett();
            gammel.viner.Add(Av(Vintype.Rodvin, "Rød")); gammel.viner[0].id = "r";
            gammel.viner.Add(Av(Vintype.Hvitvin, "Hvit")); gammel.viner[1].id = "h";
            gammel.viner.Add(Av(Vintype.Musserende, "Bobler")); gammel.viner[2].id = "m";
            void Flasken(string vin, string plass, string ekstra = "") => gammel.flasker.Add(new Flaske { id = "f" + gammel.flasker.Count, vinId = vin, plass = plass, ekstraPlass = ekstra, notater = plass });
            for (int h = 1; h <= 5; h++) for (int n = 1; n <= 5; n++) Flasken(n % 2 == 0 ? "r" : "h", $"samsung_{h}_{n}");
            Flasken("m", "samsung_bunn_1", "samsung_bunn_2");
            Flasken("h", "samsung_bunn_3"); Flasken("h", "samsung_bunn_4"); Flasken("h", "samsung_bunn_5");
            for (int n = 1; n <= 6; n++) Flasken("r", $"svart_7_foran_{n}");      // rødvin under en hvitvin
            Flasken("h", "svart_7_foran_7");
            for (int n = 1; n <= 6; n++) Flasken(n < 4 ? "r" : "h", $"svart_1_foran_{n}");
            Flasken("r", "svart_2_foran_1", "svart_2_foran_2");
            Flasken("h", "");
            new FilVinlager(sti).SkrivAsync(gammel).GetAwaiter().GetResult();

            s = Apne("Kari");
            int feil = s.FeilPlassert.Count, fremdrift = 0;
            Assert.AreEqual(39, feil);
            Feiler(s.FlyttAsync("f0", "svart_1_foran_1"), "opptatt");
            StringAssert.Contains("Samsung-skapet (fjernet)", s.EksporterCsv());
            Ok(s.RyddSkapeneAsync(n => fremdrift = n));

            Vinsamling igjen = Apne("Ola");
            Assert.GreaterOrEqual(fremdrift, feil);
            Assert.AreEqual(0, igjen.FeilPlassert.Count);
            Assert.AreEqual(1, igjen.UtenPlass.Count, "Bare den som sto uten plass fra før");
            Assert.AreEqual(gammel.flasker.Count, igjen.Viner.Sum(v => igjen.AntallPaHytta(v.id)), "Ingen flasker skal forsvinne");
            List<Flaske> alle = igjen.Viner.SelectMany(v => igjen.FlaskerAv(v.id)).ToList();
            CollectionAssert.AreEquivalent(new[] { "samsung_bunn_1", "svart_2_foran_1" }, alle.Where(f => f.ekstraPlass != "").Select(f => f.notater), "Brede flasker er fortsatt brede");
            foreach (Flaske f in alle.Where(f => f.plass != ""))
                Assert.IsTrue(Plassregister.LagetUnder(f.plass).All(p => igjen.FlaskePa(p.Id) != null), f.plass + " mangler laget under");
            Assert.AreEqual("svart_1_foran_4", alle.Single(f => f.notater == "svart_1_foran_4").plass, "En flaske som sto riktig, blir stående");
            Assert.AreEqual("samsung_1_1", igjen.Historikk("h").First(h => h.flaskeId == "f0").fraPlass);
            int hendelser = igjen.Historikk().Count;
            Ok(igjen.RyddSkapeneAsync());
            Assert.AreEqual(hendelser, igjen.Historikk().Count, "Andre gang er det ingenting å gjøre");
        }

        [Test]
        public void NyVintypeGirNyttSkapOgFulltSkapGirIngenPlass()
        {
            string id = Ok(s.RegistrerVinAsync(Eksempel("Feil type"), Nye(2, "rodvin_1_foran_1", "rodvin_1_foran_2")));
            Ok(s.RegistrerVinAsync(Av(Vintype.Hvitvin, "Hvit"), Nye(95, s.VelgPlasser(Vintype.Hvitvin, 95).ToArray())));
            Vin v = s.FinnVin(id);
            v.type = Vintype.Rose;
            Ok(s.RedigerVinAsync(v));
            Assert.AreEqual(2, s.FeilPlassert.Count);
            Ok(s.RyddSkapeneAsync());
            Assert.AreEqual(0, s.FeilPlassert.Count);
            Assert.AreEqual(1, s.UtenPlass.Count);
            Assert.AreEqual(2, s.AntallPaHytta(id));
        }

        // --- Flere brukere og lagring ---------------------------------------------------

        [Test]
        public void ToBrukereKanIkkeTaSammePlass()
        {
            Ok(s.RegistrerVinAsync(Eksempel(), Nye(2)));
            Vinsamling ola = Apne("Ola");
            string a = s.UtenPlass[0].id, b = s.UtenPlass[1].id;
            Ok(s.FlyttAsync(a, "rodvin_2_foran_2"));
            Feiler(ola.FlyttAsync(b, "rodvin_2_foran_2"), "opptatt");
            Assert.AreEqual(a, ola.FlaskePa("rodvin_2_foran_2").id, "Ola skal se det Kari gjorde");
            Ok(ola.FlyttAsync(b, "rodvin_2_foran_3"));
        }

        [Test]
        public void SammeFlaskeKanIkkeDrikkesToGanger()
        {
            string id = Ok(s.RegistrerVinAsync(Eksempel(), Nye(1)));
            Vinsamling ola = Apne("Ola");
            string f = s.UtenPlass[0].id;
            Ok(s.TaUtAsync(f));
            Feiler(ola.TaUtAsync(f), "endret av noen andre");
            Assert.AreEqual(0, ola.AntallPaHytta(id));
            Assert.AreEqual(1, Apne("Per").Historikk(id).Count(h => h.type == Hendelsestype.FlaskeTattUt));
        }

        [Test]
        public void GammelRedigeringOverskriverIkkeNyere()
        {
            string id = Ok(s.RegistrerVinAsync(Eksempel(), Nye(1)));
            Vin gammel = s.FinnVin(id), ny = s.FinnVin(id);
            ny.notater = "Ny";
            Ok(s.RedigerVinAsync(ny));
            gammel.notater = "Gammel";
            Feiler(s.RedigerVinAsync(gammel), "endret av noen andre");
            Assert.AreEqual("Ny", Apne("Ola").FinnVin(id).notater);
        }

        [Test]
        public void EndretKallesBareNarNoeErLagret()
        {
            int kall = 0;
            s.Endret += () => kall++;
            Ok(s.RegistrerVinAsync(Eksempel(), Nye(1)));
            Assert.AreEqual(1, kall);
            Feiler(s.RegistrerVinAsync(Eksempel(), Nye(1)), "fra før");
            Assert.AreEqual(1, kall);
        }

        /// <summary>Teller lagringene, og mister nettet etter et valgt antall.</summary>
        class TellendeLager : IVinlager
        {
            readonly IVinlager indre;
            public int Lagringer, StoppEtter = int.MaxValue, Storste;
            public TellendeLager(IVinlager indre) { this.indre = indre; }
            public Task<Samlingsdata> HentAsync() => indre.HentAsync();
            public Task<Samlingsdata> SkrivAsync(Endringssett e)
            {
                if (Lagringer >= StoppEtter) return Task.FromException<Samlingsdata>(new LagringsFeil("Ingen kontakt med databasen."));
                Lagringer++;
                Storste = Math.Max(Storste, e.flasker.Count);
                return indre.SkrivAsync(e);
            }
        }

        [Test]
        public void MangeFlaskerLagresIFlereOmganger()
        {
            var lager = new TellendeLager(new FilVinlager(sti));
            var v = new Vinsamling(lager, () => "Kari");
            Ok(v.HentAsync());
            // Hele skapet, med de øverste lagene først i listen
            string[] plasser = Plassregister.Alle.Where(p => p.Skap == "rodvin").OrderByDescending(p => p.Lag).Select(p => p.Id).ToArray();
            string id = Ok(v.RegistrerVinAsync(Eksempel(), Nye(96, plasser)));
            Assert.AreEqual(96, v.AntallPaHytta(id));
            Assert.IsFalse(v.LedigePlasser().Any(p => p.Skap == "rodvin"));
            Assert.AreEqual(12, lager.Lagringer);
            Assert.AreEqual(Vinsamling.FlaskerOmGangen, lager.Storste);
        }

        [Test]
        public void StoppUnderveisBeholderDetSomErLagret()
        {
            var lager = new TellendeLager(new FilVinlager(sti)) { StoppEtter = 2 };
            var v = new Vinsamling(lager, () => "Kari");
            Ok(v.HentAsync());
            Resultat r = v.RegistrerVinAsync(Eksempel(), Nye(30)).GetAwaiter().GetResult();
            Assert.IsFalse(r.Ok);
            StringAssert.Contains("Bare 16 av 30", r.Feil);
            Assert.AreEqual(16, v.AntallPaHytta(r.VinId));
            // En feil som kan oppdages på forhånd, stopper alt før noe lagres
            lager.StoppEtter = int.MaxValue;
            int for_ = lager.Lagringer;
            Feiler(v.LeggTilFlaskerAsync(r.VinId, Nye(20, Enumerable.Repeat("rodvin_1_foran_1", 12).ToArray())), "opptatt");
            Assert.AreEqual(for_, lager.Lagringer);
        }

        // --- Import fra Vivino -----------------------------------------------------------

        const string Vivinoliste = "Winery,Wine name,Vintage,Country,Wine type,Link to wine,Bottle size,Cellar note,Bin number,Cellar Location,Tag,Purchase Price,Purchase Price Currency,Purchase Date,Purchase Location,Cellar Date\n" +
            "ChÃ¢teau Test,Hommage Ã\u00A0 Kari,2020,France,Red Wine,x,0.75l,,,My cellar,,,,,,30-07-2026\n" +
            "ChÃ¢teau Test,Hommage Ã\u00A0 Kari,2020,France,Red Wine,x,0.75l,,,My cellar,,512.5,NOK,,,30-07-2026\n" +
            ",\"Brut, \"\"AÃ¿\"\"\",,Italy,Sparkling,x,1.5l,Gave fra Ola,,My cellar,,,,,,30-07-2026\n";

        static byte[] Utf8(string s) => System.Text.Encoding.UTF8.GetBytes(s);

        [Test]
        public void VivinoLeserListen()
        {
            List<Vivinovin> l = Vivino.Les(Utf8(Vivinoliste));
            Assert.AreEqual(2, l.Count);
            Assert.AreEqual("Château Test", l[0].vin.produsent);
            Assert.AreEqual("Hommage à Kari", l[0].vin.navn);
            Assert.AreEqual("Frankrike", l[0].vin.land);
            Assert.AreEqual(Vintype.Rodvin, l[0].vin.type);
            Assert.AreEqual(Flaske.UkjentPris, l[0].flasker[0].prisOre);
            Assert.AreEqual(51250, l[0].flasker[1].prisOre);
            Assert.AreEqual("Brut, \"Aÿ\"", l[1].vin.navn);
            Assert.AreEqual(0, l[1].vin.argang);
            Assert.AreEqual("Gave fra Ola. Flaske på 1,5 l", l[1].flasker[0].notat);
            Assert.AreEqual("Château", Vivino.RettTegn("Château"));
            Assert.Throws<LagringsFeil>(() => Vivino.Les(Utf8("noe,helt,annet")));
            Assert.Throws<LagringsFeil>(() => Vivino.Les(Utf8("PK ødelagt")));
        }

        [Test]
        public void VivinoLeggerBareTilDetSomMangler()
        {
            List<Vivinovin> l = Vivino.Les(Utf8(Vivinoliste));
            Vin finnes = Samlingsregler.Kopi(l[0].vin);
            finnes.produsent = "";
            Assert.IsTrue(s.RegistrerVinAsync(finnes, Nye(1, "rodvin_1_foran_1")).GetAwaiter().GetResult().Ok);
            Resultat r = Vivinoimport.LeggInnAsync(s, l).GetAwaiter().GetResult();
            Assert.IsTrue(r.Ok, r.Feil);
            Assert.AreEqual(2, s.Viner.Count);
            Assert.AreEqual(2, s.FlaskerAv(s.Viner[0].id).Count);
            Assert.IsTrue(s.FlaskerAv(s.Viner[1].id)[0].plass.StartsWith("svart"));
            Assert.IsTrue(Vivinoimport.LeggInnAsync(s, l).GetAwaiter().GetResult().Ok);
            Assert.AreEqual(3, s.Viner.Sum(v => s.AntallPaHytta(v.id)));
            Assert.AreEqual(0, s.UtenPlass.Count);
        }

        [Test]
        public void VivinoFyllerSkapeneOgLarRestenStaUtenPlass()
        {
            var v = new Vivinovin { vin = Eksempel() };
            for (int i = 0; i < 131; i++) v.flasker.Add((100 * (i / 4), ""));
            Resultat r = Vivinoimport.LeggInnAsync(s, new[] { v }).GetAwaiter().GetResult();
            Assert.IsTrue(r.Ok, r.Feil);
            Assert.AreEqual(131, s.AntallPaHytta(s.Viner[0].id));
            Assert.AreEqual(35, s.UtenPlass.Count, "Rødvin havner aldri i hvitvinsskapet");
        }

        /// <summary>Prøver en ekte liste når HYTTE_VIVINO peker på en. Listen er privat, og ligger ikke i prosjektet.</summary>
        [Test]
        public void VivinoEkteListe()
        {
            string fil = Environment.GetEnvironmentVariable("HYTTE_VIVINO");
            if (string.IsNullOrEmpty(fil)) Assert.Ignore("HYTTE_VIVINO er ikke satt.");
            List<Vivinovin> l = Vivino.Les(File.ReadAllBytes(fil));
            Resultat r = Vivinoimport.LeggInnAsync(s, l).GetAwaiter().GetResult();
            Assert.IsTrue(r.Ok, r.Feil);
            Assert.AreEqual(l.Sum(v => v.flasker.Count), s.Viner.Sum(v => s.AntallPaHytta(v.id)));
            Assert.AreEqual(l.Count, s.Viner.Count);
            Assert.AreEqual(0, s.FeilPlassert.Count);
            Assert.AreEqual(0, s.UtenPlass.Count, "Det er plass til hele listen");
            File.WriteAllText(fil + ".ut.csv", s.EksporterCsv());
            File.WriteAllLines(fil + ".stil.txt", s.Viner.Select(v => $"{v.produsent} | {v.navn} | {v.argang} | {Tekster.Navn(v.type)} | {v.land} | {Vinkunnskap.Alle.ToList().IndexOf(Vinkunnskap.Stil(v))}"));
        }

        static byte[] Pakke(string json, params (string navn, byte[] innhold)[] filer)
        {
            using (var ut = new MemoryStream())
            {
                using (var zip = new System.IO.Compression.ZipArchive(ut, System.IO.Compression.ZipArchiveMode.Create))
                    foreach (var f in filer.Append(("bilder.json", System.Text.Encoding.UTF8.GetBytes(json))))
                        using (Stream x = zip.CreateEntry(f.Item1).Open()) x.Write(f.Item2, 0, f.Item2.Length);
                return ut.ToArray();
            }
        }

        [Test]
        public void BildepakkeGirBareVinerUtenBilde()
        {
            var jpg = new byte[] { 0xFF, 0xD8, 0xFF, 1 };
            Vin med = Eksempel(), uten = Eksempel();
            med.navn = "Med"; med.bilde = "gammelt"; uten.navn = "Château Uten"; uten.produsent = "";
            Assert.IsTrue(s.RegistrerVinAsync(med, Nye(1)).GetAwaiter().GetResult().Ok);
            Assert.IsTrue(s.RegistrerVinAsync(uten, Nye(1)).GetAwaiter().GetResult().Ok);
            string json = $"[{{\"navn\":\"Med\",\"argang\":{med.argang},\"fil\":\"a.jpg\"}},{{\"navn\":\"Château Uten\",\"argang\":{uten.argang},\"fil\":\"a.jpg\"}},{{\"navn\":\"Finnes ikke\",\"fil\":\"a.jpg\"}}]";
            List<Pakkebilde> p = Bildepakke.Les(Pakke(json, ("a.jpg", jpg)));
            Assert.AreEqual((1, 1, 1), Bildepakke.Plan(s, p));

            var lager = new FilBildelager(Path.Combine(mappe, "bilder"));
            Resultat r = Bildepakke.LeggInnAsync(s, lager, p).GetAwaiter().GetResult();
            Assert.IsTrue(r.Ok, r.Feil);
            Vin etter = s.Viner.First(v => v.navn == "Château Uten");
            CollectionAssert.AreEqual(jpg, lager.HentAsync(etter.bilde).GetAwaiter().GetResult());
            Assert.AreEqual("gammelt", s.Viner.First(v => v.navn == "Med").bilde);
            Assert.AreEqual((0, 2, 1), Bildepakke.Plan(s, p));
        }

        [Test]
        public void BildepakkeAvviserAndreFiler()
        {
            Assert.Throws<LagringsFeil>(() => Bildepakke.Les(new byte[] { 1, 2, 3 }));
            Assert.Throws<LagringsFeil>(() => Bildepakke.Les(Pakke("[]")));
            Assert.Throws<LagringsFeil>(() => Bildepakke.Les(Pakke("[{\"navn\":\"A\",\"fil\":\"mangler.jpg\"}]")));
            Assert.Throws<LagringsFeil>(() => Bildepakke.Les(Pakke("[{\"navn\":\"A\",\"fil\":\"a.jpg\"}]", ("a.jpg", new byte[] { 1, 2, 3 }))));
        }

        /// <summary>Prøver den ekte bildepakken mot den ekte listen. Begge er private, og ligger ikke i prosjektet.</summary>
        [Test]
        public void EkteBildepakkePasserTilListen()
        {
            string liste = Environment.GetEnvironmentVariable("HYTTE_VIVINO"), bilder = Environment.GetEnvironmentVariable("HYTTE_BILDER");
            if (string.IsNullOrEmpty(liste) || string.IsNullOrEmpty(bilder)) Assert.Ignore("HYTTE_VIVINO eller HYTTE_BILDER er ikke satt.");
            Assert.IsTrue(Vivinoimport.LeggInnAsync(s, Vivino.Les(File.ReadAllBytes(liste))).GetAwaiter().GetResult().Ok);
            List<Pakkebilde> p = Bildepakke.Les(File.ReadAllBytes(bilder));
            Assert.AreEqual((p.Count, 0, 0), Bildepakke.Plan(s, p));
            Assert.IsTrue(Bildepakke.LeggInnAsync(s, new FilBildelager(Path.Combine(mappe, "bilder")), p).GetAwaiter().GetResult().Ok);
            Assert.AreEqual(p.Count, s.Viner.Count(v => v.bilde != ""));
        }

        class LagerUtenNett : IVinlager
        {
            public Task<Samlingsdata> HentAsync() => Task.FromResult(new Samlingsdata());
            public Task<Samlingsdata> SkrivAsync(Endringssett e) => Task.FromException<Samlingsdata>(new LagringsFeil("Ingen kontakt med databasen."));
        }

        [Test]
        public void MislykketLagringEndrerIkkeSamlingen()
        {
            var v = new Vinsamling(new LagerUtenNett(), () => "Kari");
            Feiler(v.RegistrerVinAsync(Eksempel(), Nye(1)), "ikke lagret");
            Assert.AreEqual(0, v.Viner.Count);
        }

        [Test]
        public void OdelagtFilOverskrivesIkke()
        {
            Ok(s.RegistrerVinAsync(Eksempel(), Nye(1)));
            foreach (string innhold in new[] { "{ \"format\": 1, \"flasker\": [", "", "{}" })
            {
                File.WriteAllText(sti, innhold);
                var v = new Vinsamling(new FilVinlager(sti), () => "Kari");
                Feiler(v.HentAsync(), "ødelagt");
                Feiler(v.RegistrerVinAsync(Eksempel(), Nye(1)), "ikke lagret");
                Assert.AreEqual(innhold, File.ReadAllText(sti));
            }
        }

        [Test]
        public void ManglendeFilMedReserveGirIkkeTomSamling()
        {
            Ok(s.RegistrerVinAsync(Eksempel(), Nye(1)));
            Ok(s.RegistrerVinAsync(Eksempel("B"), Nye(1)));
            File.Delete(sti);
            Feiler(new Vinsamling(new FilVinlager(sti), () => "Kari").HentAsync(), ".bak");
        }

        // --- Sikkerhetskopi -------------------------------------------------------------

        [Test]
        public void SikkerhetskopiKanGjenopprettes()
        {
            string id = Ok(s.RegistrerVinAsync(Eksempel(), Nye(2, "rodvin_1_foran_1")));
            Ok(s.TaUtAsync(s.UtenPlass[0].id));
            string kopi = s.EksporterJson();
            Feiler(s.GjenopprettAsync(kopi), "ikke tom");

            sti = Path.Combine(mappe, "ny.json");
            Vinsamling ny = Apne("Ola");
            Feiler(ny.GjenopprettAsync("tull"), "ødelagt");
            Ok(ny.GjenopprettAsync(kopi));
            Assert.AreEqual(1, Apne("Per").AntallPaHytta(id));
            Assert.AreEqual(s.Historikk().Count, ny.Historikk().Count);
            Ok(ny.TaUtAsync(ny.FlaskePa("rodvin_1_foran_1").id));
        }

        [Test]
        public void CsvTalerSkilletegnOgFormler()
        {
            Vin v = Eksempel("Navn; med \"tegn\"");
            v.notater = "=1+1";
            Ok(s.RegistrerVinAsync(v, new NyeFlasker { prisOre = 24990, plasser = { "rodvin_7_bak_1" } }));
            string linje = s.EksporterCsv().Split(new[] { "\r\n" }, StringSplitOptions.None)[1];
            StringAssert.StartsWith("\"Navn; med \"\"tegn\"\"\";Testprodusent;2019;Rødvin;", linje);
            StringAssert.Contains(";Rødvinsskapet, hylle 7, bak, plass 1;;249,90;'=1+1;", linje);
        }

        // --- Søk ------------------------------------------------------------------------

        [Test]
        public void SokFiltrererOgSorterer()
        {
            Ok(s.RegistrerVinAsync(new Vin { navn = "Åsvin", argang = 2015, land = "Frankrike", type = Vintype.Hvitvin, druer = { "Chardonnay" } }, Nye(1)));
            Ok(s.RegistrerVinAsync(new Vin { navn = "Zvin", argang = 2020, land = "Italia", type = Vintype.Rodvin, druer = { "Nebbiolo" } }, Nye(1)));
            Ok(s.RegistrerVinAsync(new Vin { navn = "Avin", land = "Italia", type = Vintype.Rodvin }, Nye(1)));
            string drukket = Ok(s.RegistrerVinAsync(new Vin { navn = "Bvin", argang = 2010, land = "Italia" }, Nye(1)));
            Ok(s.TaUtAsync(s.FlaskerAv(drukket)[0].id));

            string Navn(Vinfilter f) => string.Join(",", s.Finn(f).Select(v => v.navn));
            Assert.AreEqual("Avin,Zvin,Åsvin", Navn(new Vinfilter()));
            Assert.AreEqual("Avin,Bvin,Zvin,Åsvin", Navn(new Vinfilter { barePaHytta = false }));
            Assert.AreEqual("Åsvin,Zvin,Avin", Navn(new Vinfilter { sortering = Sortering.Argang }));
            Assert.AreEqual("Zvin,Åsvin,Avin", Navn(new Vinfilter { sortering = Sortering.Argang, synkende = true }));
            Assert.AreEqual("Avin,Zvin", Navn(new Vinfilter { type = Vintype.Rodvin }));
            Assert.AreEqual("Zvin", Navn(new Vinfilter { tekst = "italia NEBB" }));
            Assert.AreEqual("Åsvin", Navn(new Vinfilter { drue = "chardonnay" }));
        }

        [Test]
        public void KoenSlipperInnEnOmGangenIRekkefolge()
        {
            var ko = new Ko();
            Assert.IsTrue(ko.VentAsync().IsCompleted);
            Task b = ko.VentAsync(), c = ko.VentAsync();
            Assert.IsFalse(b.IsCompleted);
            ko.Slipp();
            Assert.IsTrue(b.IsCompleted);
            Assert.IsFalse(c.IsCompleted);
            ko.Slipp();
            Assert.IsTrue(c.IsCompleted);
            ko.Slipp();
            Assert.IsTrue(ko.VentAsync().IsCompleted);
        }
    }
}
