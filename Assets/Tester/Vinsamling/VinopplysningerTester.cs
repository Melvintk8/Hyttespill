using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Hytte.Kjeller.Tester
{
    public class VinopplysningerTester
    {
        static Vin V(string produsent, string navn, int argang, Vintype t) => new Vin { produsent = produsent, navn = navn, argang = argang, type = t };

        [Test]
        public void FinnerRiktigVinUansettAksenterOgRekkefolge()
        {
            Vinopplysning o = Vinopplysninger.Finn(V("R. López de Heredia", "Viña Bosconia Reserva", 2013, Vintype.Rodvin));
            StringAssert.Contains("Tempranillo", o.druer);
            Assert.AreSame(o, Vinopplysninger.Finn(V("", "vina bosconia reserva lopez de heredia", 2013, Vintype.Rodvin)));
            Assert.AreEqual("Encruzado", Vinopplysninger.Finn(V("Taboadella", "Reserva Encruzado", 2025, Vintype.Hvitvin)).druer);
            Assert.AreEqual("Alfrocheiro", Vinopplysninger.Finn(V("Taboadella", "Reserva Alfrocheiro", 2022, Vintype.Rodvin)).druer);
        }

        [Test]
        public void GjetterIkkePaLignendeViner()
        {
            Assert.IsNull(Vinopplysninger.Finn(V("", "Um Tintinho Tinto", 0, Vintype.Rodvin)));
            Assert.IsNull(Vinopplysninger.Finn(V("Antinori", "Tignanello", 2020, Vintype.Rodvin)));
            Assert.IsNull(Vinopplysninger.Finn(V("Matrot", "Meursault Rouge", 2020, Vintype.Rodvin)), "samme navn, men en annen vintype");
            Assert.IsNull(Vinopplysninger.Finn(V("", "", 0, Vintype.Ukjent)));
        }

        [Test]
        public void EnAnnenArgangFarForbeholdOgIkkeDrikkevindu()
        {
            Vin v = V("Matrot", "Meursault Blanc", 2021, Vintype.Hvitvin);
            Vinopplysning o = Vinopplysninger.Finn(v);
            StringAssert.Contains("2024-årgangen", Vinopplysninger.Forbehold(v, o));
            Assert.AreEqual("", Vinopplysninger.Lagring(v, o, 2027));
            v.argang = 2024;
            StringAssert.DoesNotContain("Opplysningene gjelder", Vinopplysninger.Forbehold(v, o));
            StringAssert.Contains("2026–2036", Vinopplysninger.Lagring(v, o, 2027));
            StringAssert.Contains("god tid", Vinopplysninger.Lagring(v, o, 2027));
            StringAssert.Contains("ligge litt", Vinopplysninger.Lagring(v, o, 2025));
            StringAssert.Contains("eldre", Vinopplysninger.Lagring(v, o, 2040));
        }

        [Test]
        public void AlleOpplysningeneHarKildeOgErHele()
        {
            Assert.AreEqual(Vinopplysninger.Alle.Length, Vinopplysninger.Alle.Select(o => o.nokkel + o.argang).Distinct().Count());
            foreach (Vinopplysning o in Vinopplysninger.Alle)
            {
                Assert.AreEqual(Sok.Normaliser(o.nokkel), o.nokkel);
                Assert.IsNotEmpty(o.omrade, o.nokkel);
                Assert.IsTrue(o.kilder.Length > 0 && o.kilder.All(k => k.Split('|').Length == 2 && Uri.IsWellFormedUriString(k.Split('|')[1], UriKind.Absolute) && k.Contains("|https://")), o.nokkel);
                Assert.IsTrue(o.til == 0 ? o.fra == 0 : o.til > o.fra && o.fra >= o.argang, o.nokkel);
                Assert.IsTrue(o.retter.Length == 0 || o.passerTil != "", o.nokkel);
                foreach (string t in new[] { o.passerTil, o.serveres, o.omrade, o.druer }) Assert.IsFalse(t.EndsWith("."), o.nokkel);
                foreach (string t in new[] { o.laget, o.smak, o.tips, o.lagring, o.merk }) Assert.IsTrue(t == "" || t.EndsWith("."), o.nokkel);
            }
        }

        [Test]
        public void DetFamilienHarFyltUtGarForanOppslaget()
        {
            Vin v = V("Bread & Butter", "Pinot Noir", 2023, Vintype.Rodvin);
            Assert.AreSame(Vinkunnskap.LettRod, Vinkunnskap.Stil(v));
            v.druer = new List<string> { "Malbec" };
            Assert.AreSame(Vinkunnskap.KraftigRod, Vinkunnskap.Stil(v));
        }

        [Test]
        public void SkriftenPaNettsidenHarAlleTegnene()
        {
            var skrift = UnityEngine.Resources.Load<UnityEngine.Font>("Nettskrift");
            Assert.IsNotNull(skrift);
            string tekst = "«»–—’“”…°%ÆØÅæøå" + string.Concat(Vinopplysninger.Alle.Select(o => o.druer + o.omrade + o.laget + o.smak + o.passerTil + o.serveres + o.tips + o.lagring + o.merk + string.Concat(o.Kilder.Select(k => k.navn))));
            Assert.AreEqual("", new string(tekst.Distinct().Where(c => !skrift.HasCharacter(c)).ToArray()));
        }

        /// <summary>Prøver den ekte listen når HYTTE_VIVINO peker på den. Hver vin skal treffe nøyaktig én opplysning, med riktig årgang.</summary>
        [Test]
        public void EkteListeHarOpplysninger()
        {
            string fil = Environment.GetEnvironmentVariable("HYTTE_VIVINO");
            if (string.IsNullOrEmpty(fil)) Assert.Ignore("HYTTE_VIVINO er ikke satt.");
            var brukt = new List<Vinopplysning>();
            var uten = new List<string>();
            foreach (Vin v in Vivino.Les(File.ReadAllBytes(fil)).Select(x => x.vin))
            {
                Vinopplysning o = Vinopplysninger.Finn(v);
                if (o == null) { uten.Add(v.navn); continue; }
                Assert.AreEqual(v.argang, o.argang, v.navn);
                brukt.Add(o);
            }
            CollectionAssert.AreEqual(new[] { "Um Tintinho Tinto" }, uten);
            Assert.AreEqual(Vinopplysninger.Alle.Length, brukt.Distinct().Count());
            Assert.AreEqual(brukt.Count, brukt.Distinct().Count());
        }
    }
}
