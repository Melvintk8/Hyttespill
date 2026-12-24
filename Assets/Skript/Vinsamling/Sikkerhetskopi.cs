using System;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Hytte.Kjeller
{
    /// <summary>JSON er en full kopi som kan leses inn igjen. CSV er en oversikt for Excel eller Numbers.</summary>
    public static class Sikkerhetskopi
    {
        public static string TilJson(Samlingsdata data) => JsonUtility.ToJson(data, true);

        /// <summary>Kaster LagringsFeil når innholdet er ødelagt eller laget av en nyere utgave av spillet.</summary>
        public static Samlingsdata FraJson(string json)
        {
            Samlingsdata data;
            try
            {
                // JsonUtility godtar tekst uten disse feltene og gir da en tom samling
                if (json == null || !json.Contains("\"format\"") || !json.Contains("\"flasker\"")) throw new ArgumentException();
                data = JsonUtility.FromJson<Samlingsdata>(json);
            }
            catch (ArgumentException e)
            {
                throw new LagringsFeil("Filen er ødelagt eller er ikke en vinsamling.", e);
            }
            if (data.format > Samlingsdata.GjeldendeFormat) throw new LagringsFeil("Filen er laget av en nyere utgave av spillet.");
            string feil = Samlingsregler.FinnFeil(data);
            if (feil != null) throw new LagringsFeil("Vinsamlingen i filen henger ikke sammen: " + feil);
            return data;
        }

        /// <summary>Én linje per flaske. Skrives med semikolon, som norsk Excel forventer.</summary>
        public static string TilCsv(Samlingsdata data)
        {
            var sb = new StringBuilder("\uFEFF");
            sb.Append("Navn;Produsent;Årgang;Type;Land;Region;Druer;Status;Plass;Kjøpsdato;Pris;Notater vin;Notater flaske\r\n");
            foreach (Flaske f in data.flasker)
            {
                Vin v = data.viner.First(x => x.id == f.vinId);
                string plass = Plassregister.Finn(f.plass)?.Visningsnavn ?? "";
                string pris = f.prisOre == Flaske.UkjentPris ? "" : (f.prisOre / 100m).ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');
                string[] felt =
                {
                    v.navn, v.produsent, v.argang == 0 ? "" : v.argang.ToString(CultureInfo.InvariantCulture), Tekster.Navn(v.type), v.land, v.region,
                    string.Join(", ", v.druer), Tekster.Navn(f.status), plass, f.kjopsdato, pris, v.notater, f.notater
                };
                sb.Append(string.Join(";", felt.Select(Felt))).Append("\r\n");
            }
            return sb.ToString();
        }

        static string Felt(string s)
        {
            // Regneark tolker tekst som starter med disse tegnene som en formel
            if (s.Length > 0 && "=+-@\t\r".IndexOf(s[0]) >= 0) s = "'" + s;
            return s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) < 0 ? s : "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }

    public static class Tekster
    {
        public static string Navn(Vintype t)
        {
            switch (t)
            {
                case Vintype.Rodvin: return "Rødvin";
                case Vintype.Hvitvin: return "Hvitvin";
                case Vintype.Rose: return "Rosé";
                case Vintype.Musserende: return "Musserende";
                case Vintype.Dessertvin: return "Dessertvin";
                case Vintype.Sterkvin: return "Sterkvin";
                case Vintype.Oransjevin: return "Oransjevin";
                default: return "Ukjent";
            }
        }

        public static string Navn(Flaskestatus s) =>
            s == Flaskestatus.PaHytta ? "På hytta" : s == Flaskestatus.Drukket ? "Drukket" : "Fjernet";
    }
}
