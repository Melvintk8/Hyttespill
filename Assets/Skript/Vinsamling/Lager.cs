using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Hytte.Kjeller
{
    /// <summary>
    /// Stedet samlingen er lagret. FilVinlager bruker en fil på maskinen, og Firestore får sin egen utgave.
    /// </summary>
    public interface IVinlager
    {
        /// <summary>Gir samme objekt som sist når ingenting er endret. Objektet skal ikke endres av den som får det.</summary>
        Task<Samlingsdata> HentAsync();

        /// <summary>
        /// Lagrer alt eller ingenting. Kaster KonfliktFeil når noe er endret av andre eller en plass er
        /// opptatt, og LagringsFeil når endringen ikke kunne lagres.
        /// Gir samlingen slik den er etter lagringen.
        /// </summary>
        Task<Samlingsdata> SkrivAsync(Endringssett endringer);
    }

    public class LagringsFeil : Exception
    {
        /// <summary>Sann når forbindelsen forsvant underveis, så endringen kan være lagret likevel.</summary>
        public bool Usikker { get; set; }

        public LagringsFeil(string melding, Exception indre = null) : base(melding, indre) { }
    }

    public class KonfliktFeil : Exception
    {
        public KonfliktFeil(string melding) : base(melding) { }
    }

    /// <summary>Regler som gjelder uansett hvor samlingen er lagret.</summary>
    public static class Samlingsregler
    {
        /// <summary>Gir en ny kopi med endringene lagt inn. Originalen endres ikke.</summary>
        public static Samlingsdata Bruk(Samlingsdata data, Endringssett e)
        {
            Samlingsdata ny = Kopi(data);
            foreach (Vin v in e.viner)
                LeggInn(ny.viner, Kopi(v), x => x.id, x => x.versjon, x => x.versjon++, "Vinen");
            foreach (Flaske f in e.flasker)
                LeggInn(ny.flasker, Kopi(f), x => x.id, x => x.versjon, x => x.versjon++, "Flasken");
            foreach (Hendelse h in e.hendelser)
                ny.hendelser.Add(Kopi(h));

            string feil = FinnFeil(ny);
            if (feil != null) throw new KonfliktFeil(feil);
            return ny;
        }

        static void LeggInn<T>(List<T> liste, T ny, Func<T, string> id, Func<T, int> versjon, Action<T> okVersjon, string hva)
        {
            int i = liste.FindIndex(x => id(x) == id(ny));
            int lagret = i < 0 ? 0 : versjon(liste[i]);
            if (lagret != versjon(ny)) throw new KonfliktFeil($"{hva} er endret av noen andre.");
            okVersjon(ny);
            if (i < 0) liste.Add(ny);
            else liste[i] = ny;
        }

        /// <summary>Null når samlingen henger sammen, ellers en forklaring på det første som er galt.</summary>
        public static string FinnFeil(Samlingsdata d)
        {
            var vinIder = new HashSet<string>();
            foreach (Vin v in d.viner)
                if (string.IsNullOrEmpty(v.id) || !vinIder.Add(v.id)) return "To viner har samme id, eller en vin mangler id.";

            var flaskeIder = new HashSet<string>();
            var opptatt = new HashSet<string>();
            foreach (Flaske f in d.flasker)
            {
                if (string.IsNullOrEmpty(f.id) || !flaskeIder.Add(f.id)) return "To flasker har samme id, eller en flaske mangler id.";
                if (!vinIder.Contains(f.vinId)) return "En flaske viser til en vin som ikke finnes.";
                if (f.status != Flaskestatus.PaHytta && (f.plass != "" || f.ekstraPlass != "")) return "En flaske som er tatt ut, har fortsatt en plass.";
                if (f.ekstraPlass != "" && !Plassregister.ErNaboer(f.plass, f.ekstraPlass)) return "En bred flaske må ha to plasser ved siden av hverandre.";
                foreach (string p in new[] { f.plass, f.ekstraPlass })
                {
                    if (p == "") continue;
                    Plass plass = Plassregister.Finn(p);
                    if (plass == null) return $"Plassen {p} finnes ikke.";
                    if (!opptatt.Add(p)) return $"{plass.Visningsnavn} er opptatt.";
                }
            }
            return null;
        }

        public static T Kopi<T>(T original) => JsonUtility.FromJson<T>(JsonUtility.ToJson(original));
    }
}
