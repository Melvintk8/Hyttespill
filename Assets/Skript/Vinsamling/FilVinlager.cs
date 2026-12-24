using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Hytte.Kjeller
{
    /// <summary>
    /// Lagrer samlingen i en fil på maskinen. Forrige utgave beholdes som .bak.
    /// Filen leses på nytt før hver lagring, så to som bruker samme fil oppdager hverandres endringer.
    /// </summary>
    public class FilVinlager : IVinlager
    {
        readonly string sti;

        public FilVinlager(string sti)
        {
            this.sti = sti;
        }

        public static string Standardsti => Path.Combine(Application.persistentDataPath, "vinsamling.json");

        public Task<Samlingsdata> HentAsync()
        {
            try { return Task.FromResult(Les()); }
            catch (LagringsFeil e) { return Task.FromException<Samlingsdata>(e); }
        }

        public Task<Samlingsdata> SkrivAsync(Endringssett endringer)
        {
            try
            {
                Samlingsdata ny = Samlingsregler.Bruk(Les(), endringer);
                Skriv(ny);
                return Task.FromResult(ny);
            }
            catch (Exception e) when (e is LagringsFeil || e is KonfliktFeil) { return Task.FromException<Samlingsdata>(e); }
        }

        Samlingsdata Les()
        {
            try
            {
                // Mangler hovedfilen mens .bak finnes, ble en lagring avbrutt. Da skal vi ikke starte på nytt med tom samling.
                if (!File.Exists(sti))
                {
                    if (File.Exists(sti + ".bak")) throw new LagringsFeil($"Vinsamlingen mangler, men forrige utgave ligger i {sti}.bak.");
                    return new Samlingsdata();
                }
                return Sikkerhetskopi.FraJson(File.ReadAllText(sti, Encoding.UTF8));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new LagringsFeil("Fikk ikke lest vinsamlingen.", e);
            }
        }

        void Skriv(Samlingsdata data)
        {
            string midlertidig = sti + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(sti));
                File.WriteAllText(midlertidig, Sikkerhetskopi.TilJson(data), new UTF8Encoding(false));
                if (File.Exists(sti)) File.Replace(midlertidig, sti, sti + ".bak");
                else File.Move(midlertidig, sti);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                throw new LagringsFeil("Fikk ikke lagret vinsamlingen.", e);
            }
        }
    }
}
