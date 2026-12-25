using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Hytte.Kjeller
{
    /// <summary>Et flaskebilde og vinen det hører til.</summary>
    public class Pakkebilde
    {
        public string produsent = "", navn = "", fil = "";
        public int argang;
        [JsonIgnore] public byte[] jpg;
    }

    /// <summary>En zip-fil med JPEG-bilder og bilder.json, som sier hvilken vin hvert bilde hører til.</summary>
    public static class Bildepakke
    {
        /// <summary>Kaster LagringsFeil når filen ikke er en bildepakke.</summary>
        public static List<Pakkebilde> Les(byte[] fil)
        {
            try
            {
                using (var zip = new ZipArchive(new MemoryStream(fil), ZipArchiveMode.Read))
                {
                    byte[] Apne(string navn, int maks)
                    {
                        ZipArchiveEntry e = zip.GetEntry(navn);
                        if (e == null || e.Length > maks) throw new InvalidDataException();
                        using (Stream inn = e.Open())
                        using (var ut = new MemoryStream()) { inn.CopyTo(ut); return ut.ToArray(); }
                    }
                    var liste = JsonConvert.DeserializeObject<List<Pakkebilde>>(Encoding.UTF8.GetString(Apne("bilder.json", 1000000)));
                    if (liste == null || liste.Count == 0) throw new InvalidDataException();
                    foreach (Pakkebilde b in liste)
                    {
                        b.jpg = Apne(b.fil, FirestoreBildelager.MaksStorrelse);
                        if (b.jpg.Length < 3 || b.jpg[0] != 0xFF || b.jpg[1] != 0xD8) throw new InvalidDataException();
                    }
                    return liste;
                }
            }
            catch (Exception e) when (e is InvalidDataException || e is JsonException || e is ArgumentException || e is NullReferenceException)
            {
                throw new LagringsFeil("Filen kunne ikke leses. Velg filen med flaskebilder.", e);
            }
        }

        /// <summary>Vinene i samlingen som bildet hører til.</summary>
        static List<Vin> Finn(Vinsamling samling, Pakkebilde b) =>
            samling.FinnDuplikater(new Vin { navn = b.navn, produsent = b.produsent, argang = b.argang });

        /// <summary>Hvor mange viner som får bilde, har bilde fra før, og ikke er registrert.</summary>
        public static (int nye, int harBilde, int mangler) Plan(Vinsamling samling, IEnumerable<Pakkebilde> pakke)
        {
            List<List<Vin>> treff = pakke.Select(b => Finn(samling, b)).ToList();
            return (treff.Sum(t => t.Count(v => v.bilde == "")), treff.Sum(t => t.Count(v => v.bilde != "")), treff.Count(t => t.Count == 0));
        }

        /// <summary>Viner som har bilde fra før, beholder det. Kan derfor kjøres flere ganger.</summary>
        /// <param name="fremdrift">Får antall bilder som er lagret så langt.</param>
        public static async Task<Resultat> LeggInnAsync(Vinsamling samling, IBildelager lager, IEnumerable<Pakkebilde> pakke, Action<int> fremdrift = null)
        {
            int lagret = 0;
            foreach (Pakkebilde b in pakke)
                foreach (Vin vin in Finn(samling, b).Where(v => v.bilde == ""))
                {
                    string feil = "";
                    try
                    {
                        // Bildet må være på plass før vinen viser til det
                        string id = Guid.NewGuid().ToString("N");
                        await lager.LagreAsync(id, b.jpg);
                        vin.bilde = id;
                        Resultat r = await samling.RedigerVinAsync(vin);
                        if (!r.Ok) feil = r.Feil;
                    }
                    catch (LagringsFeil e) { feil = e.Message; }
                    if (feil != "") return Resultat.Feilet($"Stoppet etter {lagret} bilder, ved {b.navn}. Hent filen på nytt for å fortsette. {feil}");
                    fremdrift?.Invoke(++lagret);
                }
            return Resultat.Bra("");
        }
    }
}
