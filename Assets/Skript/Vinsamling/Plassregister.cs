using System.Collections.Generic;

namespace Hytte.Kjeller
{
    public class Plass
    {
        public string Id { get; internal set; }
        /// <summary>samsung eller svart</summary>
        public string Skap { get; internal set; }
        /// <summary>1 er øverst. bunn er bunnrommet i Samsung-skapet.</summary>
        public string Hylle { get; internal set; }
        /// <summary>foran, bak eller tom</summary>
        public string Rad { get; internal set; }
        public int Nr { get; internal set; }
        /// <summary>1 er nederst, 2 ligger oppå.</summary>
        public int Lag { get; internal set; }

        /// <summary>Plassene som ligger side om side: samme skap, hylle, rad og lag.</summary>
        internal string Rekke => $"{Skap}_{Hylle}_{Rad}_{Lag}";

        public string Visningsnavn
        {
            get
            {
                string skap = Skap == "samsung" ? "Samsung-skapet" : "Svart skap";
                string hylle = Hylle == "bunn" ? "bunnrommet" : $"hylle {Hylle}";
                string rad = Rad == "" ? "" : $", {Rad}";
                return $"{skap}, {hylle}{rad}, plass {Nr}";
            }
        }
    }

    /// <summary>
    /// De 129 plassene i de to skapene. Id er navnet på objektet i 3D-modellen uten "Plass_".
    /// </summary>
    public static class Plassregister
    {
        public const string Objektprefiks = "Plass_";

        static readonly List<Plass> alle = new List<Plass>();
        static readonly Dictionary<string, Plass> perId = new Dictionary<string, Plass>();
        static readonly Dictionary<string, List<Plass>> perRekke = new Dictionary<string, List<Plass>>();

        public static IReadOnlyList<Plass> Alle => alle;

        static Plassregister()
        {
            for (int hylle = 1; hylle <= 7; hylle++)
                foreach (string rad in new[] { "foran", "bak" })
                    for (int nr = 1; nr <= (hylle == 7 ? 12 : 6); nr++)
                        Legg($"svart_{hylle}_{rad}_{nr}", "svart", hylle.ToString(), rad, nr, nr > 6 ? 2 : 1);

            for (int hylle = 1; hylle <= 5; hylle++)
                for (int nr = 1; nr <= 5; nr++)
                    Legg($"samsung_{hylle}_{nr}", "samsung", hylle.ToString(), "", nr, 1);

            for (int nr = 1; nr <= 8; nr++)
                Legg($"samsung_bunn_{nr}", "samsung", "bunn", "", nr, nr > 4 ? 2 : 1);
        }

        static void Legg(string id, string skap, string hylle, string rad, int nr, int lag)
        {
            var p = new Plass { Id = id, Skap = skap, Hylle = hylle, Rad = rad, Nr = nr, Lag = lag };
            alle.Add(p);
            perId.Add(id, p);
            if (!perRekke.TryGetValue(p.Rekke, out var rekke)) perRekke.Add(p.Rekke, rekke = new List<Plass>());
            rekke.Add(p);
        }

        public static Plass Finn(string id) => id != null && perId.TryGetValue(id, out Plass p) ? p : null;

        public static bool ErNaboer(string a, string b)
        {
            Plass pa = Finn(a), pb = Finn(b);
            return pa != null && pb != null && pa.Rekke == pb.Rekke && System.Math.Abs(pa.Nr - pb.Nr) == 1;
        }

        /// <summary>Naboplassene i samme lag, høyre side først.</summary>
        public static IEnumerable<Plass> Naboer(string id)
        {
            Plass p = Finn(id);
            if (p == null) yield break;
            foreach (int steg in new[] { 1, -1 })
            {
                Plass nabo = perRekke[p.Rekke].Find(q => q.Nr == p.Nr + steg);
                if (nabo != null) yield return nabo;
            }
        }

        /// <summary>Plassene som må være fylt før denne kan brukes. Tom for plasser i nederste lag.</summary>
        public static IReadOnlyList<Plass> LagetUnder(string id)
        {
            Plass p = Finn(id);
            if (p == null || p.Lag == 1) return new Plass[0];
            return perRekke[$"{p.Skap}_{p.Hylle}_{p.Rad}_{p.Lag - 1}"];
        }
    }
}
