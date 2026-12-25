using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace Hytte.Kjeller
{
    /// <summary>Én vin i listen fra Vivino, med flaskene i den rekkefølgen de sto.</summary>
    public class Vivinovin
    {
        public Vin vin;
        public readonly List<(int prisOre, string notat)> flasker = new List<(int, string)>();
    }

    /// <summary>Det som skjer med én vin fra listen: hvor mange som finnes fra før, og hvor mange som blir lagt til.</summary>
    public class Importlinje
    {
        public Vivinovin fra;
        /// <summary>Null når vinen ikke er registrert ennå.</summary>
        public Vin finnes;
        public int harFraFor;
        public int Nye => Math.Max(0, fra.flasker.Count - harFraFor);
    }

    /// <summary>Leser kjellerlisten som Vivino eksporterer, som regneark (xlsx) eller csv.</summary>
    public static class Vivino
    {
        static readonly Dictionary<string, string> Land = new Dictionary<string, string>
        {
            { "Argentina", "Argentina" }, { "Australia", "Australia" }, { "Austria", "Østerrike" }, { "Bulgaria", "Bulgaria" }, { "Canada", "Canada" }, { "Chile", "Chile" },
            { "China", "Kina" }, { "Croatia", "Kroatia" }, { "Czech Republic", "Tsjekkia" }, { "Denmark", "Danmark" }, { "France", "Frankrike" }, { "Georgia", "Georgia" },
            { "Germany", "Tyskland" }, { "Greece", "Hellas" }, { "Hungary", "Ungarn" }, { "Israel", "Israel" }, { "Italy", "Italia" }, { "Japan", "Japan" }, { "Lebanon", "Libanon" },
            { "Luxembourg", "Luxembourg" }, { "Moldova", "Moldova" }, { "Morocco", "Marokko" }, { "New Zealand", "New Zealand" }, { "Norway", "Norge" }, { "Portugal", "Portugal" },
            { "Romania", "Romania" }, { "Slovakia", "Slovakia" }, { "Slovenia", "Slovenia" }, { "South Africa", "Sør-Afrika" }, { "Spain", "Spania" }, { "Sweden", "Sverige" },
            { "Switzerland", "Sveits" }, { "Turkey", "Tyrkia" }, { "United Kingdom", "Storbritannia" }, { "United States", "USA" }, { "Uruguay", "Uruguay" }
        };

        /// <summary>Kaster LagringsFeil når filen ikke er en kjellerliste fra Vivino.</summary>
        public static List<Vivinovin> Les(byte[] fil)
        {
            List<string[]> rader;
            try { rader = fil.Length > 1 && fil[0] == 'P' && fil[1] == 'K' ? LesXlsx(fil) : LesCsv(Encoding.UTF8.GetString(fil).TrimStart('\uFEFF')); }
            catch (Exception e) when (e is InvalidDataException || e is XmlException || e is FormatException || e is NullReferenceException || e is ArgumentException)
            {
                throw new LagringsFeil("Filen kunne ikke leses. Velg listen du eksporterte fra Vivino.", e);
            }
            // I noen utgaver ligger hele linjen i én celle
            rader = rader.Select(r => r.Skip(1).All(string.IsNullOrEmpty) && r.Length > 0 && r[0].Contains(",") ? LesCsv(r[0]).FirstOrDefault() ?? r : r).ToList();

            int topp = rader.FindIndex(r => r.Contains("Winery") && r.Contains("Wine name"));
            if (topp < 0) throw new LagringsFeil("Fant ingen vinliste i filen. Velg listen du eksporterte fra Vivino.");
            string[] kolonner = rader[topp];

            var viner = new List<Vivinovin>();
            var perNavn = new Dictionary<string, Vivinovin>();
            foreach (string[] rad in rader.Skip(topp + 1))
            {
                string Felt(string navn)
                {
                    int i = Array.IndexOf(kolonner, navn);
                    return i < 0 || i >= rad.Length || rad[i] == null ? "" : RettTegn(rad[i]).Trim();
                }
                string navnet = Felt("Wine name"), produsent = Felt("Winery");
                if (navnet == "" && produsent == "") continue;
                if (navnet == "") { navnet = produsent; }
                int.TryParse(Felt("Vintage"), NumberStyles.None, CultureInfo.InvariantCulture, out int argang);
                string land = Felt("Country");
                var vin = new Vin
                {
                    navn = navnet, produsent = produsent, argang = argang, type = Type(Felt("Wine type")),
                    land = Land.TryGetValue(land, out string norsk) ? norsk : land
                };
                string nokkel = $"{Sok.Normaliser(produsent)}|{Sok.Normaliser(navnet)}|{argang}|{vin.type}";
                if (!perNavn.TryGetValue(nokkel, out Vivinovin v))
                {
                    perNavn.Add(nokkel, v = new Vivinovin { vin = vin });
                    viner.Add(v);
                }
                v.flasker.Add((Pris(Felt("Purchase Price"), Felt("Purchase Price Currency")), Notat(Felt("Bottle size"), Felt("Cellar note"), Felt("Purchase Price"), Felt("Purchase Price Currency"))));
            }
            if (viner.Count == 0) throw new LagringsFeil("Listen inneholder ingen viner.");
            return viner;
        }

        static Vintype Type(string t)
        {
            switch (t)
            {
                case "Red Wine": return Vintype.Rodvin;
                case "White Wine": return Vintype.Hvitvin;
                case "Rosé Wine": case "Rose Wine": case "Rosé": return Vintype.Rose;
                case "Sparkling": case "Sparkling Wine": return Vintype.Musserende;
                case "Dessert Wine": return Vintype.Dessertvin;
                case "Fortified Wine": return Vintype.Sterkvin;
                default: return Vintype.Ukjent;
            }
        }

        static int Pris(string belop, string valuta) =>
            valuta == "NOK" && decimal.TryParse(belop, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal kr) && kr >= 0 && kr < 10000000 ? (int)Math.Round(kr * 100) : Flaske.UkjentPris;

        /// <summary>Det samlingen ikke har eget felt til: uvanlig flaskestørrelse og pris i annen valuta.</summary>
        static string Notat(string storrelse, string notat, string belop, string valuta)
        {
            var deler = new List<string>();
            if (notat != "") deler.Add(notat);
            if (storrelse != "" && storrelse != "0.75l") deler.Add("Flaske på " + storrelse.Replace('.', ',').Replace("l", " l"));
            if (belop != "" && valuta != "NOK") deler.Add($"Pris {belop} {valuta}".Trim());
            return string.Join(". ", deler);
        }

        // --- Lese filer -----------------------------------------------------------------

        static List<string[]> LesXlsx(byte[] fil)
        {
            XNamespace n = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            using (var zip = new ZipArchive(new MemoryStream(fil), ZipArchiveMode.Read))
            {
                XDocument Apne(string navn)
                {
                    ZipArchiveEntry e = zip.GetEntry(navn);
                    if (e == null) return null;
                    if (e.Length > 50000000) throw new InvalidDataException();
                    using (Stream s = e.Open()) return XDocument.Load(s);
                }
                string Tekst(XElement x) => string.Concat(x.Descendants(n + "t").Select(t => t.Value));
                string[] felles = Apne("xl/sharedStrings.xml")?.Root.Elements(n + "si").Select(Tekst).ToArray() ?? new string[0];
                string ark = zip.Entries.Select(e => e.FullName).Where(x => x.StartsWith("xl/worksheets/sheet", StringComparison.Ordinal)).OrderBy(x => x, StringComparer.Ordinal).FirstOrDefault();
                if (ark == null) throw new InvalidDataException();

                var rader = new List<string[]>();
                foreach (XElement rad in Apne(ark).Descendants(n + "row"))
                {
                    var celler = new List<string>();
                    foreach (XElement c in rad.Elements(n + "c"))
                    {
                        int kolonne = 0;
                        foreach (char b in ((string)c.Attribute("r") ?? "").TakeWhile(char.IsLetter)) kolonne = kolonne * 26 + char.ToUpperInvariant(b) - 'A' + 1;
                        if (kolonne == 0) kolonne = celler.Count + 1;
                        if (kolonne > 1000) throw new InvalidDataException();
                        while (celler.Count < kolonne) celler.Add("");
                        string type = (string)c.Attribute("t"), verdi = (string)c.Element(n + "v") ?? "";
                        celler[kolonne - 1] = type == "inlineStr" ? Tekst(c) : type == "s" ? felles[int.Parse(verdi, CultureInfo.InvariantCulture)] : verdi;
                    }
                    if (celler.Count > 0) rader.Add(celler.ToArray());
                }
                return rader;
            }
        }

        static List<string[]> LesCsv(string tekst)
        {
            var rader = new List<string[]>();
            var rad = new List<string>();
            var felt = new StringBuilder();
            bool sitat = false;
            void SluttFelt() { rad.Add(felt.ToString()); felt.Clear(); }
            void SluttRad()
            {
                SluttFelt();
                if (rad.Any(f => f != "")) rader.Add(rad.ToArray());
                rad.Clear();
            }
            for (int i = 0; i < tekst.Length; i++)
            {
                char c = tekst[i];
                if (sitat)
                {
                    if (c != '"') felt.Append(c);
                    else if (i + 1 < tekst.Length && tekst[i + 1] == '"') { felt.Append('"'); i++; }
                    else sitat = false;
                }
                else if (c == '"' && felt.Length == 0) sitat = true;
                else if (c == ',') SluttFelt();
                else if (c == '\n') SluttRad();
                else if (c != '\r') felt.Append(c);
            }
            SluttRad();
            return rader;
        }

        // Windows-1252 for 0x80 til 0x9F. Resten av tegnene har samme nummer som i Unicode.
        const string Windows = "€\u0081‚ƒ„…†‡ˆ‰Š‹Œ\u008DŽ\u008F\u0090‘’“”•–—˜™š›œ\u009DžŸ";

        /// <summary>Retter tekst som er lest med feil tegnsett, så «ChÃ¢teau» blir «Château». Riktig tekst er uendret.</summary>
        public static string RettTegn(string s)
        {
            if (s.IndexOf('Ã') < 0 && s.IndexOf('Â') < 0 && s.IndexOf('â') < 0) return s;
            var byter = new byte[s.Length];
            for (int i = 0; i < s.Length; i++)
            {
                int w = Windows.IndexOf(s[i]);
                if (w >= 0) byter[i] = (byte)(0x80 + w);
                else if (s[i] <= 0xFF) byter[i] = (byte)s[i];
                else return s;
            }
            try { return new UTF8Encoding(false, true).GetString(byter); }
            catch (ArgumentException) { return s; }
        }
    }

    /// <summary>Legger viner fra Vivino inn i samlingen. Kan kjøres flere ganger: bare flasker som mangler, blir lagt til.</summary>
    public static class Vivinoimport
    {
        public static List<Importlinje> Plan(Vinsamling samling, IEnumerable<Vivinovin> liste) => liste.Select(v =>
        {
            Vin finnes = samling.FinnDuplikater(v.vin).FirstOrDefault();
            return new Importlinje { fra = v, finnes = finnes, harFraFor = finnes == null ? 0 : samling.AntallPaHytta(finnes.id) };
        }).ToList();

        /// <param name="fremdrift">Får antall flasker som er lagret så langt.</param>
        public static async Task<Resultat> LeggInnAsync(Vinsamling samling, IEnumerable<Vivinovin> liste, Action<int> fremdrift = null)
        {
            int lagret = 0;
            foreach (Vivinovin v in liste)
            {
                // Regnes ut på nytt for hver vin, for andre kan ha endret samlingen underveis
                Importlinje linje = Plan(samling, new[] { v })[0];
                string vinId = linje.finnes?.id;
                foreach (var like in v.flasker.Skip(linje.harFraFor).GroupBy(f => f))
                {
                    int antall = like.Count();
                    var nye = new NyeFlasker { antall = antall, plasser = VelgPlasser(samling, v.vin.type, antall), prisOre = like.Key.prisOre, notater = like.Key.notat };
                    Resultat r = vinId == null ? await samling.RegistrerVinAsync(v.vin, nye) : await samling.LeggTilFlaskerAsync(vinId, nye);
                    if (!r.Ok) return Resultat.Feilet($"Stoppet etter {lagret} flasker, ved {v.vin.navn}. Det som er lagret, er riktig. Trykk på knappen igjen for å fortsette. {r.Feil}");
                    vinId = r.VinId;
                    lagret += antall;
                    fremdrift?.Invoke(lagret);
                }
            }
            return Resultat.Bra("");
        }

        /// <summary>Hvitt og musserende havner helst i Samsung-skapet, resten i det svarte. Færre plasser enn flasker når skapene er fulle.</summary>
        public static List<string> VelgPlasser(Vinsamling samling, Vintype type, int antall)
        {
            string forst = type == Vintype.Hvitvin || type == Vintype.Musserende || type == Vintype.Rose || type == Vintype.Oransjevin ? "samsung" : "svart";
            List<Plass> rekkefolge = Plassregister.Alle.OrderBy(p => p.Skap == forst ? 0 : 1).ToList();
            var opptatt = new HashSet<string>(Plassregister.Alle.Where(p => samling.FlaskePa(p.Id) != null).Select(p => p.Id));
            var valgt = new List<string>();
            while (valgt.Count < antall)
            {
                Plass p = rekkefolge.Find(x => !opptatt.Contains(x.Id) && Plassregister.LagetUnder(x.Id).All(u => opptatt.Contains(u.Id)));
                if (p == null) break;
                opptatt.Add(p.Id);
                valgt.Add(p.Id);
            }
            return valgt;
        }
    }
}
