using System.Collections.Generic;

namespace Hytte.Kjeller
{
    public class Plass
    {
        public string Id { get; internal set; }
        /// <summary>rodvin, svart (hvitvinsskapet) eller samsung (fjernet)</summary>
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
                string hylle = Hylle == "bunn" ? "bunnrommet" : $"hylle {Hylle}";
                string rad = Rad == "" ? "" : $", {Rad}";
                return $"{Plassregister.Skapnavn(Skap)}, {hylle}{rad}, plass {Nr}";
            }
        }
    }

    /// <summary>
    /// De 192 plassene i de to skapene, som er like. Rødvinsskapet står til venstre for døra og har id-er som
    /// rodvin_1_foran_1. Hvitvinsskapet er det svarte skapet som alltid har stått der, og beholder svart_1_foran_1.
    /// Samsung-skapet ble fjernet 25.12.2026. Plassene i det kan ikke brukes, men finnes fortsatt i historikken,
    /// og på flasker som ikke er flyttet ennå.
    /// </summary>
    public static class Plassregister
    {
        public const string Objektprefiks = "Plass_", Rodvinsskap = "rodvin", Hvitvinsskap = "svart", FjernetSkap = "samsung";

        static readonly List<Plass> alle = new List<Plass>();
        static readonly Dictionary<string, Plass> perId = new Dictionary<string, Plass>();
        static readonly Dictionary<string, List<Plass>> perRekke = new Dictionary<string, List<Plass>>();

        public static IReadOnlyList<Plass> Alle => alle;

        static Plassregister()
        {
            foreach (string skap in new[] { Rodvinsskap, Hvitvinsskap })
            for (int hylle = 1; hylle <= 7; hylle++)
                foreach (string rad in new[] { "foran", "bak" })
                    for (int nr = 1; nr <= (hylle == 7 ? 12 : 6); nr++)
                        Legg($"{skap}_{hylle}_{rad}_{nr}", skap, hylle.ToString(), rad, nr, nr > 6 ? 2 : 1);

            for (int hylle = 1; hylle <= 5; hylle++)
                for (int nr = 1; nr <= 5; nr++)
                    Legg($"samsung_{hylle}_{nr}", "samsung", hylle.ToString(), "", nr, 1);

            for (int nr = 1; nr <= 8; nr++)
                Legg($"samsung_bunn_{nr}", "samsung", "bunn", "", nr, nr > 4 ? 2 : 1);
        }

        static void Legg(string id, string skap, string hylle, string rad, int nr, int lag)
        {
            var p = new Plass { Id = id, Skap = skap, Hylle = hylle, Rad = rad, Nr = nr, Lag = lag };
            if (skap != FjernetSkap) alle.Add(p);
            perId.Add(id, p);
            if (!perRekke.TryGetValue(p.Rekke, out var rekke)) perRekke.Add(p.Rekke, rekke = new List<Plass>());
            rekke.Add(p);
        }

        public static string Skapnavn(string skap) =>
            skap == Rodvinsskap ? "Rødvinsskapet" : skap == Hvitvinsskap ? "Hvitvinsskapet" : "Samsung-skapet (fjernet)";

        /// <summary>Rødvin har sitt eget skap. Alt annet, også musserende og rosé, står i hvitvinsskapet.</summary>
        public static string SkapFor(Vintype type) => type == Vintype.Rodvin ? Rodvinsskap : Hvitvinsskap;

        public static bool Passer(Plass p, Vintype type) => p != null && p.Skap == SkapFor(type);

        public static string FeilSkap(Vintype type) => type == Vintype.Rodvin ? "Rødvin skal stå i rødvinsskapet." : "Rødvinsskapet er bare for rødvin.";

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
