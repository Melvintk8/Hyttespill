using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace Hytte.Kjeller
{
    public class Resultat
    {
        public bool Ok { get; private set; }
        /// <summary>Forklaring som kan vises til brukeren. Tom når alt gikk bra.</summary>
        public string Feil { get; private set; } = "";
        /// <summary>Id til vinen som ble opprettet eller endret.</summary>
        public string VinId { get; private set; } = "";
        /// <summary>Fylt ut når registreringen stoppet fordi vinen ligner på noen som finnes.</summary>
        public IReadOnlyList<Vin> Duplikater { get; private set; } = new Vin[0];

        internal static Resultat Bra(string vinId) => new Resultat { Ok = true, VinId = vinId };
        internal static Resultat Feilet(string feil) => new Resultat { Feil = feil };
        /// <summary>Vinen finnes, men ikke alle flaskene kom med.</summary>
        internal static Resultat Delvis(string vinId, string feil) => new Resultat { Feil = feil, VinId = vinId };
        internal static Resultat Duplikat(List<Vin> like) => new Resultat { Feil = "Denne vinen ser ut til å være registrert fra før.", Duplikater = like };
    }

    /// <summary>Hvordan nye flasker skal registreres.</summary>
    public class NyeFlasker
    {
        public int antall = 1;
        /// <summary>Plasser i rekkefølge. Kan være færre enn antallet. Resten registreres uten plass.</summary>
        public List<string> plasser = new List<string>();
        public string kjopsdato = "";
        public int prisOre = Flaske.UkjentPris;
        public string notater = "";
    }

    /// <summary>
    /// Den ene kilden til hva som finnes på hytta. Både vinskapene og menyen leser herfra og endrer
    /// samlingen her, og oppdaterer seg når Endret kalles. Ingenting endres før det er lagret.
    /// Objektene som leses ut er kopier.
    /// </summary>
    public class Vinsamling
    {
        /// <summary>Databasen har grenser for hvor mye som kan lagres i ett. Flere flasker enn dette lagres i flere omganger.</summary>
        public const int FlaskerOmGangen = 8;

        readonly IVinlager lager;
        readonly Func<string> hvem;
        readonly Func<DateTime> klokke;
        readonly Ko ko = new Ko();
        Samlingsdata data = new Samlingsdata();

        /// <summary>Kalles etter hver lagret endring, og når samlingen er hentet på nytt.</summary>
        public event Action Endret;

        /// <param name="hvem">Navnet på den som bruker spillet nå. Havner i historikken.</param>
        /// <param name="klokke">Gir UTC-tid. Kan byttes ut i tester.</param>
        public Vinsamling(IVinlager lager, Func<string> hvem, Func<DateTime> klokke = null)
        {
            this.lager = lager;
            this.hvem = hvem;
            this.klokke = klokke ?? (() => DateTime.UtcNow);
        }

        // --- Lese -----------------------------------------------------------------------

        public List<Vin> Viner => data.viner.Select(Samlingsregler.Kopi).ToList();

        public Vin FinnVin(string id) => KopiEllerNull(data.viner.Find(v => v.id == id));

        public Flaske FinnFlaske(string id) => KopiEllerNull(data.flasker.Find(f => f.id == id));

        /// <summary>Flasken som ligger på plassen, også når en bred flaske bare har den som ekstra plass.</summary>
        public Flaske FlaskePa(string plass) =>
            string.IsNullOrEmpty(plass) ? null : KopiEllerNull(data.flasker.Find(f => f.plass == plass || f.ekstraPlass == plass));

        /// <summary>Flaskene av en vin som er på hytta nå.</summary>
        public List<Flaske> FlaskerAv(string vinId) =>
            data.flasker.Where(f => f.vinId == vinId && f.status == Flaskestatus.PaHytta).Select(Samlingsregler.Kopi).ToList();

        /// <summary>Flaskene av en vin som er drukket eller fjernet.</summary>
        public List<Flaske> UttatteAv(string vinId) =>
            data.flasker.Where(f => f.vinId == vinId && f.status != Flaskestatus.PaHytta).Select(Samlingsregler.Kopi).ToList();

        public int AntallPaHytta(string vinId) => data.flasker.Count(f => f.vinId == vinId && f.status == Flaskestatus.PaHytta);

        public List<Flaske> UtenPlass =>
            data.flasker.Where(f => f.status == Flaskestatus.PaHytta && f.plass == "").Select(Samlingsregler.Kopi).ToList();

        /// <summary>Historikken, nyeste først. Utelat vinId for å få alt.</summary>
        public List<Hendelse> Historikk(string vinId = null) =>
            data.hendelser.Where(h => vinId == null || h.vinId == vinId).Reverse().Select(Samlingsregler.Kopi).ToList();

        public List<Vin> Finn(Vinfilter filter) => Sok.Finn(data.viner, filter, AntallPaHytta).Select(Samlingsregler.Kopi).ToList();

        /// <summary>Ledige plasser som kan brukes nå. Øvre lag er med først når laget under er fullt.</summary>
        public List<Plass> LedigePlasser()
        {
            HashSet<string> opptatt = Opptatt(data);
            return Plassregister.Alle.Where(p => !opptatt.Contains(p.Id) && LagetUnderErFullt(p.Id, opptatt)).ToList();
        }

        /// <summary>Flasker som står i feil skap for vintypen, eller i et skap som er fjernet.</summary>
        public List<Flaske> FeilPlassert => data.flasker.Where(ErFeilPlassert).Select(Samlingsregler.Kopi).ToList();

        bool ErFeilPlassert(Flaske f) => f.plass != "" && !Plassregister.Passer(Plassregister.Finn(f.plass), TypeTil(f.vinId));

        Vintype TypeTil(string vinId) => data.viner.Find(v => v.id == vinId)?.type ?? Vintype.Ukjent;

        /// <summary>Ledige plasser til nye flasker av typen. Færre plasser enn flasker når skapet er fullt.</summary>
        public List<string> VelgPlasser(Vintype type, int antall)
        {
            HashSet<string> opptatt = Opptatt(data);
            var valgt = new List<string>();
            while (valgt.Count < antall)
            {
                string p = NesteLedige(type, false, opptatt).plass;
                if (p == "") break;
                valgt.Add(p);
            }
            return valgt;
        }

        /// <summary>Første ledige plass i skapet for typen, merket som opptatt. Tom når det ikke er noen.</summary>
        static (string plass, string ekstra) NesteLedige(Vintype type, bool bred, HashSet<string> opptatt)
        {
            foreach (Plass p in Plassregister.Alle)
            {
                if (!Plassregister.Passer(p, type) || opptatt.Contains(p.Id) || !LagetUnderErFullt(p.Id, opptatt)) continue;
                string nabo = bred ? Plassregister.Naboer(p.Id).Select(n => n.Id).FirstOrDefault(n => !opptatt.Contains(n)) : "";
                if (nabo == null) continue;
                opptatt.Add(p.Id);
                if (bred) opptatt.Add(nabo);
                return (p.Id, nabo);
            }
            return ("", "");
        }

        /// <summary>Viner med samme navn og årgang. Ulik produsent teller bare når begge har oppgitt en.</summary>
        public List<Vin> FinnDuplikater(Vin vin)
        {
            string navn = Sok.Normaliser(vin.navn), produsent = Sok.Normaliser(vin.produsent);
            return data.viner.Where(v =>
            {
                string annen = Sok.Normaliser(v.produsent);
                return v.id != vin.id && v.argang == vin.argang && Sok.Normaliser(v.navn) == navn &&
                       (produsent == "" || annen == "" || produsent == annen);
            }).Select(Samlingsregler.Kopi).ToList();
        }

        public string EksporterJson() => Sikkerhetskopi.TilJson(data);

        public string EksporterCsv() => Sikkerhetskopi.TilCsv(data);

        // --- Endre ----------------------------------------------------------------------

        /// <summary>Henter samlingen fra lageret. Kaller Endret når noe er nytt.</summary>
        public async Task<Resultat> HentAsync()
        {
            await ko.VentAsync();
            bool nytt;
            try
            {
                Samlingsdata hentet = await lager.HentAsync();
                nytt = !ReferenceEquals(hentet, data);
                data = hentet;
            }
            catch (LagringsFeil e) { return Resultat.Feilet(e.Message); }
            finally { ko.Slipp(); }
            if (nytt) Endret?.Invoke();
            return Resultat.Bra("");
        }

        /// <summary>
        /// Registrerer en ny vin med flasker. Finnes det en som ligner, stopper registreringen og
        /// Duplikater fylles ut. Kall på nytt med tillatDuplikat hvis brukeren vil registrere likevel,
        /// eller bruk LeggTilFlaskerAsync på vinen som finnes.
        /// </summary>
        public async Task<Resultat> RegistrerVinAsync(Vin vin, NyeFlasker flasker, bool tillatDuplikat = false)
        {
            string stopp = SjekkNye(flasker, vin.type);
            if (stopp != null) return Resultat.Feilet(stopp);
            List<NyeFlasker> deler = Del(flasker);
            Resultat r = await EndreAsync(e =>
            {
                Vin ny = Samlingsregler.Kopi(vin);
                ny.id = NyId();
                ny.versjon = 0;
                string feil = RyddOgSjekk(ny);
                if (feil != null) return Resultat.Feilet(feil);
                List<Vin> like = FinnDuplikater(ny);
                if (like.Count > 0 && !tillatDuplikat) return Resultat.Duplikat(like);

                e.viner.Add(ny);
                Logg(e, Hendelsestype.VinRegistrert, ny.id);
                feil = LagFlasker(e, ny.id, ny.type, deler[0]);
                return feil == null ? Resultat.Bra(ny.id) : Resultat.Feilet(feil);
            });
            return r.Ok ? await LagreRestenAsync(r.VinId, deler, flasker.antall) : r;
        }

        public async Task<Resultat> LeggTilFlaskerAsync(string vinId, NyeFlasker flasker)
        {
            string stopp = SjekkNye(flasker, TypeTil(vinId));
            if (stopp != null) return Resultat.Feilet(stopp);
            List<NyeFlasker> deler = Del(flasker);
            Resultat r = await LeggTilDelAsync(vinId, deler[0]);
            return r.Ok ? await LagreRestenAsync(vinId, deler, flasker.antall) : r;
        }

        /// <summary>Lagrer resten av en stor registrering. Stopper den underveis, er det som er lagret, fortsatt riktig.</summary>
        async Task<Resultat> LagreRestenAsync(string vinId, List<NyeFlasker> deler, int antall)
        {
            int lagret = deler[0].antall;
            foreach (NyeFlasker del in deler.Skip(1))
            {
                Resultat r = await LeggTilDelAsync(vinId, del);
                if (!r.Ok) return Resultat.Delvis(vinId, $"Bare {lagret} av {antall} flasker ble lagret. Legg til resten på nytt. {r.Feil}");
                lagret += del.antall;
            }
            return Resultat.Bra(vinId);
        }

        /// <summary>Nederste lag først, for det øverste kan bare brukes når laget under er fullt.</summary>
        static List<NyeFlasker> Del(NyeFlasker n)
        {
            List<string> plasser = n.plasser.OrderBy(p => Plassregister.Finn(p)?.Lag ?? 0).ToList();
            var deler = new List<NyeFlasker>();
            for (int i = 0; i < n.antall; i += FlaskerOmGangen)
                deler.Add(new NyeFlasker
                {
                    antall = Math.Min(FlaskerOmGangen, n.antall - i), plasser = plasser.Skip(i).Take(FlaskerOmGangen).ToList(),
                    kjopsdato = n.kjopsdato, prisOre = n.prisOre, notater = n.notater
                });
            return deler;
        }

        /// <summary>Sjekker hele registreringen før noe lagres.</summary>
        string SjekkNye(NyeFlasker n, Vintype type)
        {
            if (n.antall < 1 || n.antall > Plassregister.Alle.Count) return $"Antallet må være mellom 1 og {Plassregister.Alle.Count}.";
            if (n.plasser.Count > n.antall) return "Det er valgt flere plasser enn flasker.";
            return SjekkKjop(n.kjopsdato, n.prisOre) ?? SjekkPlassering(n.plasser.Select((p, i) => new Flaske { id = "ny" + i, plass = p ?? "" }).ToList(), type);
        }

        Task<Resultat> LeggTilDelAsync(string vinId, NyeFlasker flasker)
        {
            return EndreAsync(e =>
            {
                if (!data.viner.Exists(v => v.id == vinId)) return Resultat.Feilet("Fant ikke vinen.");
                string feil = LagFlasker(e, vinId, TypeTil(vinId), flasker);
                return feil == null ? Resultat.Bra(vinId) : Resultat.Feilet(feil);
            });
        }

        /// <summary>Lagrer endrede opplysninger om en vin. Bruk en kopi fra FinnVin, så oppdages endringer fra andre.</summary>
        public Task<Resultat> RedigerVinAsync(Vin vin)
        {
            return EndreAsync(e =>
            {
                Vin ny = Samlingsregler.Kopi(vin);
                if (!data.viner.Exists(v => v.id == ny.id)) return Resultat.Feilet("Fant ikke vinen.");
                string feil = RyddOgSjekk(ny);
                if (feil != null) return Resultat.Feilet(feil);
                e.viner.Add(ny);
                Logg(e, Hendelsestype.VinRedigert, ny.id);
                return Resultat.Bra(ny.id);
            });
        }

        /// <summary>Endrer kjøpsdato, pris og notater på én flaske. Plass og status endres med de andre metodene.</summary>
        public Task<Resultat> RedigerFlaskeAsync(Flaske flaske)
        {
            return EndreAsync(e =>
            {
                Flaske f = FinnFlaske(flaske.id);
                if (f == null) return Resultat.Feilet("Fant ikke flasken.");
                string feil = SjekkKjop(flaske.kjopsdato, flaske.prisOre);
                if (feil != null) return Resultat.Feilet(feil);
                f.versjon = flaske.versjon;
                f.kjopsdato = flaske.kjopsdato ?? "";
                f.prisOre = flaske.prisOre;
                f.notater = (flaske.notater ?? "").Trim();
                e.flasker.Add(f);
                Logg(e, Hendelsestype.FlaskeRedigert, f.vinId, f.id);
                return Resultat.Bra(f.vinId);
            });
        }

        /// <summary>
        /// Flytter en flaske til en ledig plass. Tom plass betyr at den står på hytta utenfor skapene.
        /// Brede flasker oppgir også naboplassen de dekker.
        /// </summary>
        public Task<Resultat> FlyttAsync(string flaskeId, string plass, string ekstraPlass = "")
        {
            return EndreAsync(e =>
            {
                Flaske f = FinnFlaske(flaskeId);
                if (f == null) return Resultat.Feilet("Fant ikke flasken.");
                if (f.status != Flaskestatus.PaHytta) return Resultat.Feilet("Flasken er tatt ut. Sett den tilbake først.");
                return Plasser(e, f, plass, ekstraPlass, Hendelsestype.FlaskeFlyttet);
            });
        }

        /// <summary>
        /// Flytter alle flasker som står i feil skap, til ledige plasser i det riktige. Er det fullt, blir de stående uten
        /// fast plass. Lagres i flere omganger. Stopper det underveis, er det som er lagret, riktig, og resten kan flyttes senere.
        /// </summary>
        /// <param name="fremdrift">Får antall flasker som er flyttet så langt.</param>
        public async Task<Resultat> RyddSkapeneAsync(Action<int> fremdrift = null)
        {
            int flyttet = 0;
            while (SkalRyddes().Count > 0)
            {
                int antall = 0;
                Resultat r = await EndreAsync(e =>
                {
                    List<Flaske> del = SkalRyddes().Take(FlaskerOmGangen).ToList();
                    if (del.Count == 0) return Resultat.Feilet("Noen andre har flyttet flaskene.");
                    HashSet<string> opptatt = Opptatt(data, new HashSet<string>(del.Select(f => f.id)));
                    foreach (Flaske f in del)
                    {
                        string fra = f.plass;
                        (f.plass, f.ekstraPlass) = NesteLedige(TypeTil(f.vinId), f.ekstraPlass != "", opptatt);
                        e.flasker.Add(f);
                        Logg(e, Hendelsestype.FlaskeFlyttet, f.vinId, f.id, fra, f.plass);
                    }
                    antall = del.Count;
                    return Resultat.Bra("");
                });
                if (!r.Ok) return SkalRyddes().Count == 0 ? Resultat.Bra("") : Resultat.Feilet($"Stoppet etter {flyttet} flasker. {r.Feil}");
                flyttet += antall;
                fremdrift?.Invoke(flyttet);
            }
            return Resultat.Bra("");
        }

        /// <summary>Rødvin først, så det blir plass til de andre. Til slutt flasker som mistet laget de lå på.</summary>
        List<Flaske> SkalRyddes()
        {
            List<Flaske> feil = FeilPlassert.OrderBy(f => TypeTil(f.vinId) != Vintype.Rodvin).ThenBy(f => f.vinId, StringComparer.Ordinal).ToList();
            if (feil.Count > 0) return feil;
            HashSet<string> opptatt = Opptatt(data);
            return data.flasker.Where(f => f.plass != "" && !LagetUnderErFullt(f.plass, opptatt)).Select(Samlingsregler.Kopi).ToList();
        }

        /// <summary>Tar flasken ut av samlingen. Den beholdes i historikken og kan settes tilbake.</summary>
        public Task<Resultat> TaUtAsync(string flaskeId, bool drukket = true, string notat = "")
        {
            return EndreAsync(e =>
            {
                Flaske f = FinnFlaske(flaskeId);
                if (f == null) return Resultat.Feilet("Fant ikke flasken.");
                if (f.status != Flaskestatus.PaHytta) return Resultat.Feilet("Flasken er allerede tatt ut.");
                string fra = f.plass;
                f.status = drukket ? Flaskestatus.Drukket : Flaskestatus.Fjernet;
                f.plass = "";
                f.ekstraPlass = "";
                e.flasker.Add(f);
                Logg(e, Hendelsestype.FlaskeTattUt, f.vinId, f.id, fra, "", notat);
                return Resultat.Bra(f.vinId);
            });
        }

        /// <summary>Angrer at en flaske ble tatt ut.</summary>
        public Task<Resultat> SettTilbakeAsync(string flaskeId, string plass = "", string ekstraPlass = "")
        {
            return EndreAsync(e =>
            {
                Flaske f = FinnFlaske(flaskeId);
                if (f == null) return Resultat.Feilet("Fant ikke flasken.");
                if (f.status == Flaskestatus.PaHytta) return Resultat.Feilet("Flasken er allerede på hytta.");
                f.status = Flaskestatus.PaHytta;
                return Plasser(e, f, plass, ekstraPlass, Hendelsestype.FlaskeSattTilbake);
            });
        }

        /// <summary>Leser inn en JSON-sikkerhetskopi. Går bare når samlingen er tom, så ingenting blir overskrevet.</summary>
        public Task<Resultat> GjenopprettAsync(string json)
        {
            return EndreAsync(e =>
            {
                if (data.viner.Count > 0 || data.flasker.Count > 0) return Resultat.Feilet("Samlingen er ikke tom. Sikkerhetskopien ble ikke lest inn.");
                Samlingsdata kopi;
                try { kopi = Sikkerhetskopi.FraJson(json); }
                catch (LagringsFeil feil) { return Resultat.Feilet(feil.Message); }
                foreach (Vin v in kopi.viner) { v.versjon = 0; e.viner.Add(v); }
                foreach (Flaske f in kopi.flasker) { f.versjon = 0; e.flasker.Add(f); }
                e.hendelser.AddRange(kopi.hendelser);
                return Resultat.Bra("");
            });
        }

        // --- Internt --------------------------------------------------------------------

        /// <summary>Bygger endringen, lagrer den og oppdaterer samlingen, én endring om gangen.</summary>
        async Task<Resultat> EndreAsync(Func<Endringssett, Resultat> bygg)
        {
            Resultat resultat;
            await ko.VentAsync();
            try
            {
                var e = new Endringssett();
                resultat = bygg(e);
                if (!resultat.Ok) return resultat;
                try
                {
                    Samlingsregler.Bruk(data, e);       // stopper feil før noe sendes
                    data = await lager.SkrivAsync(e);
                }
                catch (KonfliktFeil konflikt)
                {
                    // Vis det som faktisk er lagret, så brukeren kan prøve igjen
                    data = await lager.HentAsync();
                    resultat = Resultat.Feilet(konflikt.Message + " Samlingen er oppdatert. Prøv igjen.");
                }
            }
            catch (LagringsFeil feil)
            {
                return Resultat.Feilet(feil.Usikker ? feil.Message : feil.Message + " Endringen er ikke lagret.");
            }
            finally
            {
                ko.Slipp();
            }
            Endret?.Invoke();
            return resultat;
        }

        Resultat Plasser(Endringssett e, Flaske f, string plass, string ekstraPlass, Hendelsestype type)
        {
            string fra = f.plass;
            f.plass = plass ?? "";
            f.ekstraPlass = ekstraPlass ?? "";
            string feil = SjekkPlassering(new List<Flaske> { f }, TypeTil(f.vinId));
            if (feil != null) return Resultat.Feilet(feil);
            e.flasker.Add(f);
            Logg(e, type, f.vinId, f.id, fra, f.plass);
            return Resultat.Bra(f.vinId);
        }

        string LagFlasker(Endringssett e, string vinId, Vintype type, NyeFlasker n)
        {
            var nye = new List<Flaske>();
            for (int i = 0; i < n.antall; i++)
            {
                nye.Add(new Flaske
                {
                    id = NyId(), vinId = vinId, plass = i < n.plasser.Count ? n.plasser[i] ?? "" : "",
                    kjopsdato = n.kjopsdato ?? "", prisOre = n.prisOre, notater = (n.notater ?? "").Trim()
                });
            }
            string feil = SjekkPlassering(nye, type);
            if (feil != null) return feil;
            foreach (Flaske f in nye)
            {
                e.flasker.Add(f);
                Logg(e, Hendelsestype.FlaskeLagtTil, vinId, f.id, "", f.plass);
            }
            return null;
        }

        /// <summary>Sjekker flasker av samme type som får ny plass, mot hvordan skapene blir når alle er satt inn.</summary>
        string SjekkPlassering(List<Flaske> flyttet, Vintype type)
        {
            var ider = new HashSet<string>(flyttet.Select(f => f.id));
            HashSet<string> opptatt = Opptatt(data, ider);
            foreach (Flaske f in flyttet)
            {
                if (f.plass == "" && f.ekstraPlass != "") return "Velg en plass til flasken.";
                foreach (string p in new[] { f.plass, f.ekstraPlass })
                {
                    if (p == "") continue;
                    Plass plass = Plassregister.Finn(p);
                    if (plass == null || plass.Skap == Plassregister.FjernetSkap) return "Plassen finnes ikke.";
                    if (!Plassregister.Passer(plass, type)) return Plassregister.FeilSkap(type);
                    if (!opptatt.Add(p)) return $"{plass.Visningsnavn} er opptatt.";
                }
                if (f.ekstraPlass != "" && !Plassregister.ErNaboer(f.plass, f.ekstraPlass)) return "En bred flaske må ha to plasser ved siden av hverandre.";
            }
            foreach (Flaske f in flyttet)
                if (f.plass != "" && !LagetUnderErFullt(f.plass, opptatt)) return "Laget under må være fullt først.";
            return null;
        }

        static HashSet<string> Opptatt(Samlingsdata d, HashSet<string> utenom = null)
        {
            var s = new HashSet<string>();
            foreach (Flaske f in d.flasker)
            {
                if (utenom != null && utenom.Contains(f.id)) continue;
                if (f.plass != "") s.Add(f.plass);
                if (f.ekstraPlass != "") s.Add(f.ekstraPlass);
            }
            return s;
        }

        static bool LagetUnderErFullt(string plass, HashSet<string> opptatt) => Plassregister.LagetUnder(plass).All(p => opptatt.Contains(p.Id));

        string RyddOgSjekk(Vin v)
        {
            v.navn = (v.navn ?? "").Trim();
            v.produsent = (v.produsent ?? "").Trim();
            v.land = (v.land ?? "").Trim();
            v.region = (v.region ?? "").Trim();
            v.notater = (v.notater ?? "").Trim();
            v.druer = v.druer.Select(d => (d ?? "").Trim()).Where(d => d != "").Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (v.navn == "") return "Vinen må ha et navn.";
            if (v.argang != 0 && (v.argang < 1800 || v.argang > klokke().Year)) return "Årgangen ser ikke riktig ut.";
            return null;
        }

        static string SjekkKjop(string dato, int prisOre)
        {
            if (!string.IsNullOrEmpty(dato) && !DateTime.TryParseExact(dato, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                return "Kjøpsdatoen ser ikke riktig ut.";
            return prisOre < Flaske.UkjentPris ? "Prisen kan ikke være negativ." : null;
        }

        void Logg(Endringssett e, Hendelsestype type, string vinId, string flaskeId = "", string fra = "", string til = "", string notat = "")
        {
            e.hendelser.Add(new Hendelse
            {
                id = NyId(), tid = klokke().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture), hvem = hvem() ?? "",
                type = type, vinId = vinId, flaskeId = flaskeId, fraPlass = fra, tilPlass = til, notat = (notat ?? "").Trim()
            });
        }

        static string NyId() => Guid.NewGuid().ToString("N");

        static T KopiEllerNull<T>(T x) where T : class => x == null ? null : Samlingsregler.Kopi(x);
    }
}
