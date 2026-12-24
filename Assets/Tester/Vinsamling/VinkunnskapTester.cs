using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Hytte.Kjeller.Tester
{
    public class VinkunnskapTester
    {
        static Vin V(Vintype t, string drue = "", string region = "", string navn = "x", int argang = 0) =>
            new Vin { type = t, navn = navn, region = region, argang = argang, druer = drue.Split(',').Select(d => d.Trim()).Where(d => d != "").ToList() };

        [Test]
        public void DruaBestemmerStilen()
        {
            Assert.AreSame(Vinkunnskap.LettRod, Vinkunnskap.Stil(V(Vintype.Rodvin, "Pinot Noir")));
            Assert.AreSame(Vinkunnskap.StramRod, Vinkunnskap.Stil(V(Vintype.Rodvin, "Nebbiolo, Barbera")));
            Assert.AreSame(Vinkunnskap.MiddelsRod, Vinkunnskap.Stil(V(Vintype.Rodvin, "Nero d'Avola")));
            Assert.AreSame(Vinkunnskap.AromatiskHvit, Vinkunnskap.Stil(V(Vintype.Hvitvin, "Gewürztraminer")));
            Assert.AreSame(Vinkunnskap.FriskHvit, Vinkunnskap.Stil(V(Vintype.Hvitvin, "Grüner Veltliner")));
            Assert.AreSame(Vinkunnskap.LettRod, Vinkunnskap.Stil(V(Vintype.Rodvin, "Pinot Noir", "Bordeaux")), "drua går foran regionen");
        }

        [Test]
        public void RegionOgNavnBrukesNarDruaMangler()
        {
            Assert.AreSame(Vinkunnskap.StramRod, Vinkunnskap.Stil(V(Vintype.Rodvin, "", "Barolo")));
            Assert.AreSame(Vinkunnskap.KraftigRod, Vinkunnskap.Stil(V(Vintype.Rodvin, "", "", "Châteauneuf-du-Pape Vieilles Vignes")));
            Assert.AreSame(Vinkunnskap.LettRod, Vinkunnskap.Stil(V(Vintype.Rodvin, "", "Bourgogne")));
            Assert.AreSame(Vinkunnskap.FyldigHvit, Vinkunnskap.Stil(V(Vintype.Hvitvin, "", "Bourgogne")));
            Assert.AreSame(Vinkunnskap.FriskHvit, Vinkunnskap.Stil(V(Vintype.Hvitvin, "", "Chablis")));
            Assert.AreSame(Vinkunnskap.Rod, Vinkunnskap.Stil(V(Vintype.Rodvin, "Ukjent drue", "Napavalleyen")), "bare hele ord teller");
        }

        [Test]
        public void TypenMaVareKjent()
        {
            Assert.IsNull(Vinkunnskap.Stil(V(Vintype.Ukjent, "Nebbiolo")));
            foreach (Vintype t in Enum.GetValues(typeof(Vintype)))
                if (t != Vintype.Ukjent) Assert.IsNotNull(Vinkunnskap.Stil(V(t)), t.ToString());
            Assert.AreSame(Vinkunnskap.SotMusserende, Vinkunnskap.Stil(V(Vintype.Musserende, "", "", "Moscato d'Asti")));
        }

        [Test]
        public void AlleStilerErFullstendige()
        {
            foreach (Vinstil s in Vinkunnskap.Alle)
            {
                foreach (string t in new[] { s.navn, s.smak, s.temperatur, s.hverdag, s.spesielt, s.servering }) Assert.IsNotEmpty(t, s.navn);
                Assert.IsTrue(s.tilAr > s.fraAr || !string.IsNullOrEmpty(s.lagring), s.navn);
                Assert.AreEqual(s.mat.Count, s.mat.Select(m => m.rett).Distinct().Count(), s.navn);
                Assert.IsTrue(s.mat.Count > 0 && s.mat.All(m => m.poeng >= 2 && m.poeng <= 3 && m.hvorfor != ""), s.navn);
            }
            foreach (Matrett r in Enum.GetValues(typeof(Matrett)))
                Assert.IsTrue(Vinkunnskap.Alle.Any(s => s.mat.Any(m => m.rett == r && m.poeng == 3)), r.ToString());
        }

        [Test]
        public void LagringRegnesFraArgangen()
        {
            Vinstil s = Vinkunnskap.KraftigRod;
            StringAssert.Contains("2023–2032", Vinkunnskap.Lagring(V(Vintype.Rodvin, argang: 2020), s, 2026));
            StringAssert.Contains("god tid", Vinkunnskap.Lagring(V(Vintype.Rodvin, argang: 2020), s, 2023));
            StringAssert.Contains("ligge litt til", Vinkunnskap.Lagring(V(Vintype.Rodvin, argang: 2020), s, 2022));
            StringAssert.Contains("eldre", Vinkunnskap.Lagring(V(Vintype.Rodvin, argang: 2020), s, 2033));
            StringAssert.DoesNotContain("omtrent", Vinkunnskap.Lagring(V(Vintype.Rodvin), s, 2026));
        }

        [Test]
        public void ForslagKommerBareFraVinerPaHytta()
        {
            string fil = Path.Combine(Path.GetTempPath(), "hytte_mat_" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var s = new Vinsamling(new FilVinlager(fil), () => "Kari");
                Assert.IsTrue(s.HentAsync().GetAwaiter().GetResult().Ok);
                string Ny(Vin v)
                {
                    Resultat r = s.RegistrerVinAsync(v, new NyeFlasker { antall = 1 }).GetAwaiter().GetResult();
                    Assert.IsTrue(r.Ok, r.Feil);
                    return r.VinId;
                }
                Ny(V(Vintype.Rodvin, "Merlot", navn: "Middels"));
                string kraftig = Ny(V(Vintype.Rodvin, "Malbec", navn: "Kraftig"));
                Ny(V(Vintype.Hvitvin, "Riesling", navn: "Hvit"));
                Ny(V(Vintype.Ukjent, "Malbec", navn: "Uten type"));
                CollectionAssert.AreEqual(new[] { "Kraftig", "Middels" }, Vinkunnskap.TilRett(s, Matrett.Biff).Select(f => f.vin.navn));
                Assert.IsTrue(s.TaUtAsync(s.FlaskerAv(kraftig)[0].id, true).GetAwaiter().GetResult().Ok);
                CollectionAssert.AreEqual(new[] { "Middels" }, Vinkunnskap.TilRett(s, Matrett.Biff).Select(f => f.vin.navn));
                Assert.AreEqual(0, Vinkunnskap.TilRett(s, Matrett.Dessert).Count);
            }
            finally
            {
                foreach (string f in new[] { fil, fil + ".bak" }) File.Delete(f);
            }
        }
    }
}
