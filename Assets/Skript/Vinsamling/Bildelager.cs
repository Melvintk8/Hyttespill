using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Hytte.Kjeller
{
    /// <summary>Flaskebilder som JPEG. Et bilde endres aldri. Et nytt bilde av samme vin får ny id.</summary>
    public interface IBildelager
    {
        Task LagreAsync(string id, byte[] jpg);
        /// <summary>Null når bildet ikke finnes. Kaster LagringsFeil uten kontakt.</summary>
        Task<byte[]> HentAsync(string id);
    }

    public class FilBildelager : IBildelager
    {
        readonly string mappe;

        public FilBildelager(string mappe)
        {
            this.mappe = mappe;
        }

        string Sti(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.All(char.IsLetterOrDigit)) throw new LagringsFeil("Bildet har en ugyldig id.");
            return Path.Combine(mappe, id + ".jpg");
        }

        public Task LagreAsync(string id, byte[] jpg)
        {
            try
            {
                Directory.CreateDirectory(mappe);
                File.WriteAllBytes(Sti(id), jpg);
                return Task.CompletedTask;
            }
            catch (LagringsFeil e) { return Task.FromException(e); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return Task.FromException(new LagringsFeil("Fikk ikke lagret bildet.", e)); }
        }

        public Task<byte[]> HentAsync(string id)
        {
            try { return Task.FromResult(File.Exists(Sti(id)) ? File.ReadAllBytes(Sti(id)) : null); }
            catch (LagringsFeil e) { return Task.FromException<byte[]>(e); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return Task.FromException<byte[]>(new LagringsFeil("Fikk ikke lest bildet.", e)); }
        }
    }

    /// <summary>
    /// Bildene ligger i Firestore med ett dokument per bilde. De hentes bare når de vises, og én gang per maskin.
    /// </summary>
    public class FirestoreBildelager : IBildelager
    {
        /// <summary>Tilgangsreglene avviser større bilder.</summary>
        public const int MaksStorrelse = 699000;

        readonly INett nett;
        readonly Func<Task<string>> token;
        readonly Func<string> brukerId;
        readonly FilBildelager lokalt;
        readonly string adresse;

        public FirestoreBildelager(INett nett, string prosjektId, Func<Task<string>> token, Func<string> brukerId, string mappe)
        {
            this.nett = nett;
            this.token = token;
            this.brukerId = brukerId;
            lokalt = new FilBildelager(mappe);
            adresse = $"https://firestore.googleapis.com/v1/projects/{prosjektId}/databases/(default)/documents/bilder";
        }

        public async Task LagreAsync(string id, byte[] jpg)
        {
            if (jpg.Length > MaksStorrelse) throw new LagringsFeil("Bildet er for stort.");
            var dokument = new JObject
            {
                ["fields"] = new JObject
                {
                    ["data"] = new JObject { ["bytesValue"] = Convert.ToBase64String(jpg) },
                    ["lagretAv"] = new JObject { ["stringValue"] = brukerId() }
                }
            };
            Nettsvar svar = await nett.SendAsync("POST", $"{adresse}?documentId={id}&mask.fieldPaths=lagretAv", dokument.ToString(Formatting.None), await token());
            if (!svar.Ok) throw new LagringsFeil(svar.kode == 0 ? "Ingen kontakt med databasen." : $"Bildet ble ikke lagret ({svar.kode}).");
            await PaMaskinen(id, jpg);
        }

        public async Task<byte[]> HentAsync(string id)
        {
            byte[] fraFor = await lokalt.HentAsync(id);
            if (fraFor != null) return fraFor;

            Nettsvar svar = await nett.SendAsync("GET", $"{adresse}/{id}", null, await token());
            if (svar.kode == 404) return null;
            if (!svar.Ok) throw new LagringsFeil(svar.kode == 0 ? "Ingen kontakt med databasen." : $"Bildet kunne ikke hentes ({svar.kode}).");
            byte[] jpg;
            try { jpg = Convert.FromBase64String((string)JObject.Parse(svar.tekst).SelectToken("fields.data.bytesValue") ?? ""); }
            catch (Exception e) when (e is JsonException || e is FormatException) { throw new LagringsFeil("Bildet kunne ikke leses.", e); }
            await PaMaskinen(id, jpg);
            return jpg;
        }

        /// <summary>Bare for å slippe å hente bildet igjen, så det gjør ikke noe om det mislykkes.</summary>
        async Task PaMaskinen(string id, byte[] jpg)
        {
            try { await lokalt.LagreAsync(id, jpg); }
            catch (LagringsFeil) { }
        }
    }
}
