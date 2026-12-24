using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Hytte.Kjeller
{
    public enum Sortering { Navn, Type, Land, Region, Argang, Produsent }

    /// <summary>Tomme felt betyr at det ikke filtreres på dem.</summary>
    public class Vinfilter
    {
        /// <summary>Alle ordene må finnes et sted i navn, produsent, årgang, land, region eller druer.</summary>
        public string tekst = "";
        public Vintype? type;
        public string land = "";
        public string region = "";
        public string drue = "";
        public int argang;
        public bool barePaHytta = true;
        public Sortering sortering = Sortering.Navn;
        public bool synkende;
    }

    public static class Sok
    {
        static readonly StringComparer Norsk = StringComparer.Create(CultureInfo.GetCultureInfo("nb-NO"), true);

        /// <summary>Små bokstaver, uten aksenter og skilletegn, så «Château  Musar» og «chateau musar» blir like.</summary>
        public static string Normaliser(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in (s ?? "").Normalize(NormalizationForm.FormD))
            {
                if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
                else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && c != '\'' && c != '’') sb.Append(' ');
            }
            return string.Join(" ", sb.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }

        public static List<Vin> Finn(IEnumerable<Vin> viner, Vinfilter f, Func<string, int> antallPaHytta)
        {
            string[] ord = Normaliser(f.tekst).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            IEnumerable<Vin> treff = viner.Where(v =>
                (!f.barePaHytta || antallPaHytta(v.id) > 0) &&
                (f.type == null || v.type == f.type) &&
                (f.argang == 0 || v.argang == f.argang) &&
                Lik(f.land, v.land) && Lik(f.region, v.region) &&
                (string.IsNullOrWhiteSpace(f.drue) || v.druer.Any(d => Lik(f.drue, d))) &&
                HarAlle(v, ord));

            // Viner som mangler opplysningen det sorteres på, kommer alltid sist
            IOrderedEnumerable<Vin> sortert;
            switch (f.sortering)
            {
                case Sortering.Type: sortert = Etter(treff, v => v.type == Vintype.Ukjent, v => (int)v.type, null, f.synkende); break;
                case Sortering.Argang: sortert = Etter(treff, v => v.argang == 0, v => v.argang, null, f.synkende); break;
                case Sortering.Land: sortert = Etter(treff, v => v.land == "", v => v.land, Norsk, f.synkende); break;
                case Sortering.Region: sortert = Etter(treff, v => v.region == "", v => v.region, Norsk, f.synkende); break;
                case Sortering.Produsent: sortert = Etter(treff, v => v.produsent == "", v => v.produsent, Norsk, f.synkende); break;
                default: sortert = Etter(treff, v => false, v => v.navn, Norsk, f.synkende); break;
            }
            return sortert.ThenBy(v => v.navn, Norsk).ThenBy(v => v.argang).ThenBy(v => v.id, StringComparer.Ordinal).ToList();
        }

        static IOrderedEnumerable<Vin> Etter<T>(IEnumerable<Vin> v, Func<Vin, bool> mangler, Func<Vin, T> nokkel, IComparer<T> regel, bool synkende)
        {
            var delt = v.OrderBy(mangler);
            return synkende ? delt.ThenByDescending(nokkel, regel) : delt.ThenBy(nokkel, regel);
        }

        static bool Lik(string filter, string verdi) => string.IsNullOrWhiteSpace(filter) || Normaliser(filter) == Normaliser(verdi);

        static bool HarAlle(Vin v, string[] ord)
        {
            if (ord.Length == 0) return true;
            string alt = Normaliser($"{v.navn} {v.produsent} {v.argang} {v.land} {v.region} {string.Join(" ", v.druer)} {Tekster.Navn(v.type)}");
            return ord.All(alt.Contains);
        }
    }
}
