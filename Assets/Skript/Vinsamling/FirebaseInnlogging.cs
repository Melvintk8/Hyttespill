using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Hytte.Kjeller
{
    /// <summary>Innloggingen er avvist eller utløpt. Meldingen kan vises til brukeren.</summary>
    public class InnloggingsFeil : LagringsFeil
    {
        public InnloggingsFeil(string melding) : base(melding) { }
    }

    /// <summary>
    /// Logger inn med e-post og passord, og holder innloggingen ved like. Passordet lagres aldri.
    /// Det som lagres på maskinen, er en nøkkel fra Firebase som holder brukeren innlogget til neste gang.
    /// </summary>
    public class FirebaseInnlogging
    {
        const string Konto = "https://identitytoolkit.googleapis.com/v1/accounts:";
        const string Fornying = "https://securetoken.googleapis.com/v1/token";

        [Serializable]
        class Lagret
        {
            public string fornyelse = "";
            public string brukerId = "";
            public string epost = "";
            public string navn = "";
        }

        readonly INett nett;
        readonly string apiNokkel, sti;
        readonly Func<DateTime> klokke;
        readonly SemaphoreSlim ko = new SemaphoreSlim(1, 1);
        Lagret bruker;
        string token = "";
        DateTime utloper;

        public FirebaseInnlogging(INett nett, string apiNokkel, string sti, Func<DateTime> klokke = null)
        {
            this.nett = nett;
            this.apiNokkel = apiNokkel;
            this.sti = sti;
            this.klokke = klokke ?? (() => DateTime.UtcNow);
            bruker = Les();
        }

        public bool ErInnlogget => bruker != null;
        public string BrukerId => bruker?.brukerId ?? "";
        public string Epost => bruker?.epost ?? "";
        /// <summary>Navnet som havner i historikken. Tomt til brukeren har skrevet det inn.</summary>
        public string Navn => bruker?.navn ?? "";

        public async Task LoggInnAsync(string epost, string passord)
        {
            JObject svar = await KontoAsync("signInWithPassword",
                new JObject { ["email"] = (epost ?? "").Trim(), ["password"] = passord ?? "", ["returnSecureToken"] = true });
            bruker = new Lagret
            {
                fornyelse = (string)svar["refreshToken"], brukerId = (string)svar["localId"],
                epost = (string)svar["email"], navn = (string)svar["displayName"] ?? ""
            };
            NyttToken((string)svar["idToken"], (string)svar["expiresIn"]);
            Skriv();
        }

        public async Task SettNavnAsync(string navn)
        {
            navn = (navn ?? "").Trim();
            await KontoAsync("update", new JObject { ["idToken"] = await TokenAsync(), ["displayName"] = navn, ["returnSecureToken"] = false });
            bruker.navn = navn;
            Skriv();
        }

        /// <summary>Ber Firebase sende en e-post der brukeren kan velge nytt passord.</summary>
        public Task GlemtPassordAsync(string epost) =>
            KontoAsync("sendOobCode", new JObject { ["requestType"] = "PASSWORD_RESET", ["email"] = (epost ?? "").Trim() });

        public void LoggUt()
        {
            bruker = null;
            token = "";
            try { File.Delete(sti); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        /// <summary>Et gyldig token til databasen. Fornyes når det er mindre enn fem minutter igjen.</summary>
        public async Task<string> TokenAsync()
        {
            await ko.WaitAsync();
            try
            {
                if (bruker == null) throw new InnloggingsFeil("Du må logge inn.");
                if (token != "" && klokke() < utloper.AddMinutes(-5)) return token;

                Nettsvar svar = await nett.SendAsync("POST", $"{Fornying}?key={apiNokkel}",
                    "grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(bruker.fornyelse), null, "application/x-www-form-urlencoded");
                if (svar.kode == 400 || svar.kode == 401 || svar.kode == 403)
                {
                    string feil = Feilkode(svar.tekst);
                    if (feil.StartsWith("TOKEN_EXPIRED") || feil.StartsWith("USER_") || feil.StartsWith("INVALID_REFRESH_TOKEN"))
                    {
                        LoggUt();
                        throw new InnloggingsFeil("Du er logget ut. Logg inn på nytt.");
                    }
                }
                if (!svar.Ok) throw new LagringsFeil(Forklar(svar));
                JObject o = Tolk(svar.tekst);
                bruker.fornyelse = (string)o["refresh_token"];
                NyttToken((string)o["id_token"], (string)o["expires_in"]);
                Skriv();
                return token;
            }
            finally { ko.Release(); }
        }

        async Task<JObject> KontoAsync(string handling, JObject innhold)
        {
            Nettsvar svar = await nett.SendAsync("POST", $"{Konto}{handling}?key={apiNokkel}", innhold.ToString(Formatting.None));
            if (!svar.Ok) throw new InnloggingsFeil(Forklar(svar));
            return Tolk(svar.tekst);
        }

        void NyttToken(string nytt, string sekunder)
        {
            token = nytt;
            utloper = klokke().AddSeconds(int.TryParse(sekunder, out int s) ? s : 3600);
        }

        static string Forklar(Nettsvar svar)
        {
            if (svar.kode == 0) return "Ingen kontakt med nettet.";
            string kode = Feilkode(svar.tekst);
            if (kode.StartsWith("INVALID_LOGIN_CREDENTIALS") || kode.StartsWith("INVALID_PASSWORD") || kode.StartsWith("EMAIL_NOT_FOUND"))
                return "Feil e-post eller passord.";
            if (kode.StartsWith("INVALID_EMAIL") || kode.StartsWith("MISSING_EMAIL")) return "Skriv inn en gyldig e-postadresse.";
            if (kode.StartsWith("MISSING_PASSWORD")) return "Skriv inn passordet.";
            if (kode.StartsWith("USER_DISABLED")) return "Brukeren er slått av.";
            if (kode.StartsWith("TOO_MANY_ATTEMPTS")) return "For mange forsøk. Vent litt og prøv igjen.";
            return $"Innloggingen svarte med en feil ({svar.kode}).";
        }

        static string Feilkode(string tekst)
        {
            try { return (string)JObject.Parse(tekst).SelectToken("error.message") ?? ""; }
            catch (JsonException) { return ""; }
        }

        static JObject Tolk(string tekst)
        {
            try { return JObject.Parse(tekst); }
            catch (JsonException) { throw new LagringsFeil("Fikk et svar som ikke kunne leses."); }
        }

        Lagret Les()
        {
            try
            {
                if (!File.Exists(sti)) return null;
                var l = UnityEngine.JsonUtility.FromJson<Lagret>(File.ReadAllText(sti));
                return string.IsNullOrEmpty(l?.fornyelse) ? null : l;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return null; }
        }

        void Skriv()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(sti));
                File.WriteAllText(sti, UnityEngine.JsonUtility.ToJson(bruker));
            }
            // Da må brukeren logge inn igjen neste gang, men alt virker nå
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }
    }
}
