using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Hytte.Kjeller
{
    /// <summary>
    /// Lagrer samlingen i Firestore. Dokumentet samling/tilstand har et løpenummer, rev, som øker med én
    /// for hver lagring. Alt som lagres samtidig får samme rev, så spillet henter bare det som er nyere enn
    /// det har fra før. Lagringen går bare gjennom hvis rev er den samme som da endringen ble sjekket.
    /// Vinsamling sørger for at bare ett kall går om gangen.
    /// </summary>
    public class FirestoreVinlager : IVinlager
    {
        const int Forsok = 5;

        readonly INett nett;
        readonly Func<Task<string>> token;
        readonly Func<string> brukerId;
        readonly string navnerot, dokumenter;

        Samlingsdata siste;
        long rev;
        string tilstandOppdatert;       // null når tilstand ikke finnes ennå

        public FirestoreVinlager(INett nett, string prosjektId, Func<Task<string>> token, Func<string> brukerId)
        {
            this.nett = nett;
            this.token = token;
            this.brukerId = brukerId;
            navnerot = $"projects/{prosjektId}/databases/(default)/documents";
            dokumenter = "https://firestore.googleapis.com/v1/" + navnerot;
        }

        public async Task<Samlingsdata> HentAsync()
        {
            for (int i = 0; i < Forsok; i++)
            {
                (long na, string oppdatert) = await TilstandAsync();
                if (siste != null && na == rev) return siste;

                // Lavere rev betyr at databasen er byttet ut, og da må alt hentes på nytt
                bool forfra = siste == null || na < rev;
                Samlingsdata ny = forfra ? new Samlingsdata() : Samlingsregler.Kopi(siste);
                if (na > 0)
                {
                    long etter = forfra ? 0 : rev;
                    foreach (JObject d in await NyereAsync("viner", etter)) Flett(ny.viner, Les<Vin>(d), v => v.id);
                    foreach (JObject d in await NyereAsync("flasker", etter)) Flett(ny.flasker, Les<Flaske>(d), f => f.id);
                    foreach (JObject d in (await NyereAsync("hendelser", etter)).OrderBy(d => Tall(d, "rev")).ThenBy(d => Tall(d, "nr")))
                        Flett(ny.hendelser, Les<Hendelse>(d), h => h.id);
                }
                // Lagret noen midt i hentingen, kan delene være fra ulike tidspunkt
                if ((await TilstandAsync()).rev != na) continue;

                siste = ny;
                rev = na;
                tilstandOppdatert = oppdatert;
                return siste;
            }
            throw new LagringsFeil("Samlingen endres av andre akkurat nå. Prøv igjen.");
        }

        public async Task<Samlingsdata> SkrivAsync(Endringssett endringer)
        {
            if (siste == null) await HentAsync();
            for (int i = 0; i < Forsok; i++)
            {
                Samlingsdata ny = Samlingsregler.Bruk(siste, endringer);
                Nettsvar svar = await SendAsync("POST", dokumenter + ":commit", Lagring(endringer));
                if (svar.Ok)
                {
                    siste = ny;
                    rev++;
                    tilstandOppdatert = (string)Tolk(svar.tekst).SelectToken("writeResults[0].updateTime");
                    return siste;
                }
                if (svar.kode == 0 || svar.kode >= 500) return await FinnUtAvAsync(endringer, svar);

                // Avvist. Har noen andre lagret i mellomtiden, prøver vi på nytt oppå deres endring.
                long gammel = rev;
                await HentAsync();
                if (rev == gammel) throw Feil(svar);
            }
            throw new LagringsFeil("Samlingen endres av andre akkurat nå. Prøv igjen.");
        }

        /// <summary>Forbindelsen forsvant under lagringen. Sjekker om endringen kom fram likevel.</summary>
        async Task<Samlingsdata> FinnUtAvAsync(Endringssett e, Nettsvar svar)
        {
            try { await HentAsync(); }
            catch (LagringsFeil)
            {
                throw new LagringsFeil("Forbindelsen forsvant. Endringen kan være lagret, så sjekk samlingen når nettet er tilbake.") { Usikker = true };
            }
            if (e.hendelser.Count > 0 && siste.hendelser.Exists(h => h.id == e.hendelser[0].id)) return siste;
            throw Feil(svar);
        }

        // --- Lese -----------------------------------------------------------------------

        async Task<(long rev, string oppdatert)> TilstandAsync()
        {
            Nettsvar svar = await SendAsync("GET", dokumenter + "/samling/tilstand");
            if (svar.kode == 404) return (0, null);
            if (!svar.Ok) throw Feil(svar);
            JObject d = Tolk(svar.tekst);
            if (Tall(d, "format") > Samlingsdata.GjeldendeFormat) throw new LagringsFeil("Vinsamlingen krever en nyere utgave av spillet.");
            return (Tall(d, "rev"), (string)d["updateTime"]);
        }

        async Task<List<JObject>> NyereAsync(string samling, long etter)
        {
            var sporring = new JObject
            {
                ["structuredQuery"] = new JObject
                {
                    ["from"] = new JArray(new JObject { ["collectionId"] = samling }),
                    ["where"] = new JObject
                    {
                        ["fieldFilter"] = new JObject
                        {
                            ["field"] = new JObject { ["fieldPath"] = "rev" },
                            ["op"] = "GREATER_THAN",
                            ["value"] = Heltall(etter)
                        }
                    }
                }
            };
            Nettsvar svar = await SendAsync("POST", dokumenter + ":runQuery", sporring.ToString(Formatting.None));
            if (!svar.Ok) throw Feil(svar);
            try { return LesJson<JArray>(svar.tekst).Select(r => r["document"] as JObject).Where(d => d != null).ToList(); }
            catch (JsonException) { throw Uleselig(); }
        }

        static void Flett<T>(List<T> liste, T ny, Func<T, string> id)
        {
            int i = liste.FindIndex(x => id(x) == id(ny));
            if (i < 0) liste.Add(ny);
            else liste[i] = ny;
        }

        static T Les<T>(JObject dokument)
        {
            var o = new JObject();
            foreach (JProperty felt in ((JObject)dokument["fields"]).Properties())
            {
                var verdi = (JObject)felt.Value;
                if (verdi["stringValue"] != null) o[felt.Name] = verdi["stringValue"];
                else if (verdi["integerValue"] != null) o[felt.Name] = long.Parse((string)verdi["integerValue"]);
                else if (verdi["arrayValue"] != null) o[felt.Name] = new JArray((verdi["arrayValue"]["values"] ?? new JArray()).Select(v => v["stringValue"]));
            }
            o["id"] = ((string)dokument["name"]).Split('/').Last();
            return JsonUtility.FromJson<T>(o.ToString(Formatting.None));
        }

        static long Tall(JObject dokument, string felt) => long.Parse((string)dokument.SelectToken($"fields.{felt}.integerValue") ?? "0");

        // --- Skrive ---------------------------------------------------------------------

        string Lagring(Endringssett e)
        {
            long ny = rev + 1;
            var skriv = new JArray
            {
                new JObject
                {
                    ["update"] = new JObject
                    {
                        ["name"] = navnerot + "/samling/tilstand",
                        ["fields"] = new JObject { ["rev"] = Heltall(ny), ["format"] = Heltall(Samlingsdata.GjeldendeFormat) }
                    },
                    ["currentDocument"] = tilstandOppdatert == null
                        ? new JObject { ["exists"] = false }
                        : new JObject { ["updateTime"] = tilstandOppdatert }
                }
            };
            foreach (Vin v in e.viner) skriv.Add(Dokument("viner", v.id, v, ny, v.versjon + 1));
            foreach (Flaske f in e.flasker) skriv.Add(Dokument("flasker", f.id, f, ny, f.versjon + 1));
            for (int i = 0; i < e.hendelser.Count; i++)
            {
                JObject d = Dokument("hendelser", e.hendelser[i].id, e.hendelser[i], ny, 0);
                d["update"]["fields"]["nr"] = Heltall(i);
                d["update"]["fields"]["lagretAv"] = new JObject { ["stringValue"] = brukerId() };
                skriv.Add(d);
            }
            return new JObject { ["writes"] = skriv }.ToString(Formatting.None);
        }

        JObject Dokument(string samling, string id, object innhold, long nyRev, int versjon)
        {
            var felt = new JObject();
            foreach (JProperty p in LesJson<JObject>(JsonUtility.ToJson(innhold)).Properties())
            {
                if (p.Name == "id") continue;
                if (p.Value.Type == JTokenType.Integer) felt[p.Name] = Heltall((long)p.Value);
                else if (p.Value is JArray liste)
                    felt[p.Name] = new JObject { ["arrayValue"] = new JObject { ["values"] = new JArray(liste.Select(x => new JObject { ["stringValue"] = x })) } };
                else felt[p.Name] = new JObject { ["stringValue"] = (string)p.Value };
            }
            if (versjon > 0) felt["versjon"] = Heltall(versjon);
            felt["rev"] = Heltall(nyRev);
            return new JObject { ["update"] = new JObject { ["name"] = $"{navnerot}/{samling}/{id}", ["fields"] = felt } };
        }

        static JObject Heltall(long n) => new JObject { ["integerValue"] = n.ToString() };

        // --- Felles ---------------------------------------------------------------------

        async Task<Nettsvar> SendAsync(string metode, string adresse, string kropp = null) =>
            await nett.SendAsync(metode, adresse, kropp, await token());

        /// <summary>Lar datoer stå som tekst. Ellers gjør Json.NET dem om, og updateTime og kjøpsdato blir feil.</summary>
        static T LesJson<T>(string tekst) where T : JToken =>
            JsonConvert.DeserializeObject<T>(tekst, new JsonSerializerSettings { DateParseHandling = DateParseHandling.None });

        static JObject Tolk(string tekst)
        {
            try { return LesJson<JObject>(tekst); }
            catch (JsonException) { throw Uleselig(); }
        }

        static LagringsFeil Uleselig() => new LagringsFeil("Fikk et svar fra databasen som ikke kunne leses.");

        static LagringsFeil Feil(Nettsvar svar)
        {
            switch (svar.kode)
            {
                case 0: return new LagringsFeil("Ingen kontakt med databasen.");
                case 401:
                case 403: return new LagringsFeil("Databasen ga ikke tilgang.");
                case 429: return new LagringsFeil("Dagens gratiskvote i databasen er brukt opp.");
                default: return new LagringsFeil($"Databasen svarte med en feil ({svar.kode}).");
            }
        }
    }
}
