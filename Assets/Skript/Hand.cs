using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Åpner vinskapene, og plukker opp, flytter og tar ut flasker. Ligger på Spiller sammen med Forsteperson.
/// </summary>
public class Hand : MonoBehaviour
{
    [Header("Koblinger")]
    [SerializeField] Transform kamera;
    [Tooltip("Teksten nederst på skjermen. Platen bak er forelderen, og skjules når det ikke er noe å vise.")]
    [SerializeField] Text hint;
    [SerializeField] Vinkjeller kjeller;
    [SerializeField] Flaskevisning flaskePrefab;
    [SerializeField] Hender hender;

    [Header("Sikte")]
    [SerializeField] float rekkevidde = 1.8f;
    [Tooltip("Hvor langt fra midten av siktet en flaske kan være, i meter.")]
    [SerializeField] float slingring = 0.06f;

    /// <summary>Det spilleren kan gjøre. Rekkefølgen er den samme som i Taster.</summary>
    public enum Handling { Bruk, Tilbake, TaUt, Bred, Info, Valg1, Valg2 }
    static readonly string[] Taster = { "E", "Q", "F", "B", "I", "1", "2" };

    InputAction[] knapper;
    readonly HashSet<Handling> trykket = new HashSet<Handling>();
    readonly List<(Handling, string)> valg = new List<(Handling, string)>();
    Vinskap[] skap;
    Flaske holdt;
    bool holdtErBred, velgerUttak, lagrer, varLast;
    Flaskevisning iHanden, forslag;
    Infokort kort;
    readonly HashSet<string> ledige = new HashSet<string>();
    string melding = "";
    float meldingTil;

    void Awake()
    {
        knapper = new[]
        {
            Knapp("<Keyboard>/e", "<Mouse>/leftButton", "<Gamepad>/buttonSouth"),
            Knapp("<Keyboard>/q", "<Mouse>/rightButton", "<Gamepad>/buttonNorth"),
            Knapp("<Keyboard>/f", "<Gamepad>/buttonWest"),
            Knapp("<Keyboard>/b", "<Gamepad>/rightShoulder"),
            Knapp("<Keyboard>/i", "<Gamepad>/dpad/up"),
            Knapp("<Keyboard>/1", "<Keyboard>/numpad1", "<Gamepad>/dpad/left"),
            Knapp("<Keyboard>/2", "<Keyboard>/numpad2", "<Gamepad>/dpad/right")
        };
        skap = FindObjectsByType<Vinskap>();
    }

    static InputAction Knapp(params string[] knapper)
    {
        var a = new InputAction(type: InputActionType.Button);
        foreach (string k in knapper)
            if (!Beroring.Aktiv || !k.StartsWith("<Mouse>")) a.AddBinding(k);       // en finger kan også telle som museklikk
        return a;
    }

    /// <summary>Det som kan gjøres akkurat nå, det viktigste først. Beroring lager knapper av det.</summary>
    public IReadOnlyList<(Handling, string)> Valg => valg;

    /// <summary>For knappene på skjermen. Virker som om tasten ble trykket.</summary>
    public void Trykk(Handling h) => trykket.Add(h);

    bool Ned(Handling h) => trykket.Contains(h) || knapper[(int)h].WasPressedThisFrame();

    void Tilby(Handling h, string tekst) => valg.Add((h, tekst));

    void OnEnable()
    {
        foreach (InputAction a in knapper) a.Enable();
        kjeller.Endret += SamlingEndret;
        if (kjeller.Samling != null) SamlingEndret();       // noe kan være endret i menyen
    }

    void OnDisable()
    {
        foreach (InputAction a in knapper) a.Disable();
        kjeller.Endret -= SamlingEndret;
        trykket.Clear();
        valg.Clear();
        if (hint != null) VisTekst("");
        if (hint != null) kort?.Skjul();
    }

    void OnDestroy()
    {
        foreach (InputAction a in knapper) a.Dispose();
    }

    void Update()
    {
        // Klikket som låser musa igjen etter Esc, skal ikke gjøre noe mer
        bool last = Beroring.Aktiv || Cursor.lockState == CursorLockMode.Locked;
        bool klar = last && varLast && !lagrer;
        varLast = last;
        valg.Clear();
        if (!klar)
        {
            trykket.Clear();
            VisForslag(null, null, "");
            VisTekst(Time.time < meldingTil ? melding : "");
            return;
        }

        string tekst = holdt == null ? TomHand() : velgerUttak ? VelgUttak() : FullHand();
        trykket.Clear();
        if (!Beroring.Aktiv) tekst = MedTaster(tekst);
        if (kjeller.Feil != "") tekst = tekst == "" ? kjeller.Feil : kjeller.Feil + "\n" + tekst;
        VisTekst(Time.time < meldingTil ? melding : tekst);
    }

    /// <summary>Teksten med tastene under: det viktigste på egen linje, og resten samlet på én.</summary>
    string MedTaster(string tekst)
    {
        var linjer = new List<string>();
        if (tekst != "") linjer.Add(tekst);
        string Linje((Handling h, string t) v) => $"{Taster[(int)v.h]}  {v.t}";
        linjer.AddRange(valg.Where(v => v.Item1 == Handling.Bruk).Select(Linje));
        string resten = string.Join("    ", valg.Where(v => v.Item1 != Handling.Bruk).Select(Linje));
        if (resten != "") linjer.Add(resten);
        return string.Join("\n", linjer);
    }

    // --- Tom hånd -----------------------------------------------------------------------

    string TomHand()
    {
        Skapdor dor = DorISiktet(out bool pekerPaBladet);
        if (!pekerPaBladet)
        {
            var opptatt = Plassregister.Alle.Select(p => p.Id).Where(p => !ledige.Contains(p));
            if (Sikt(opptatt, out _, out string plass))
            {
                Flaske f = kjeller.Samling.FlaskePa(plass);
                if (f != null)
                {
                    if (Ned(Handling.Bruk)) Lofte(f);
                    Tilby(Handling.Bruk, "Ta flasken");
                    return $"{Vinnavn(f)}\n{Plassregister.Finn(f.plass).Visningsnavn}";
                }
            }
        }
        Dorhint(dor);
        return "";
    }

    void Lofte(Flaske f)
    {
        holdt = f;
        holdtErBred = f.ekstraPlass != "";
        velgerUttak = false;
        iHanden = Instantiate(flaskePrefab, hender.Flaskegrep);
        iHanden.VisType(kjeller.Samling.FinnVin(f.vinId).type);
        hender.Holder = true;
        hender.KomFra(Punkt(f.plass));
        kjeller.FlaskeIHanden = f.id;
    }

    void Slipp()
    {
        if (iHanden != null) Destroy(iHanden.gameObject);
        iHanden = null;
        holdt = null;
        hender.Holder = false;
        velgerUttak = false;
        kort?.Skjul();
        VisForslag(null, null, "");
        kjeller.FlaskeIHanden = "";
    }

    // --- Flaske i hånden ----------------------------------------------------------------

    string FullHand()
    {
        if (Ned(Handling.Tilbake))
        {
            string hjem = holdt.plass;
            Slipp();
            hender.KomFra(Punkt(hjem));
            return "";
        }
        if (Ned(Handling.TaUt))
        {
            velgerUttak = true;
            return "";
        }
        if (Ned(Handling.Bred)) holdtErBred = !holdtErBred;
        if (Ned(Handling.Info)) VekslInfo();

        Skapdor dor = DorISiktet(out bool pekerPaBladet);
        Vintype type = kjeller.Samling.FinnVin(holdt.vinId).type;
        if (!pekerPaBladet && Sikt(ledige.Where(p => Plassregister.Passer(Plassregister.Finn(p), type) && (!holdtErBred || Nabo(p) != "")), out Vinskap s, out string plass))
        {
            string ekstra = holdtErBred ? Nabo(plass) : "";
            VisForslag(s, plass, ekstra);
            if (Ned(Handling.Bruk))
            {
                _ = SettInn(plass, ekstra);
                return "";
            }
            Tilby(Handling.Bruk, Beroring.Aktiv ? "Sett inn her" : "Sett inn " + Vinnavn(holdt));
            TilbyFlaskevalg();
            return Plassregister.Finn(plass).Visningsnavn;
        }
        VisForslag(null, null, "");
        bool vedDor = Dorhint(dor);
        TilbyFlaskevalg();
        bool feilSkap = vedDor && dor.ErApen && dor.TryGetComponent(out Vinskap ved) && ved.Skap != Plassregister.SkapFor(type);
        return feilSkap ? Plassregister.FeilSkap(type) : vedDor ? "" : Vinnavn(holdt);
    }

    void TilbyFlaskevalg()
    {
        Tilby(Handling.Info, kort != null && kort.Synlig ? "Skjul info" : "Info og mat");
        Tilby(Handling.Tilbake, "Sett tilbake");
        Tilby(Handling.TaUt, "Ta ut av samlingen");
        Tilby(Handling.Bred, holdtErBred ? "Vanlig flaske" : "Bred flaske, to plasser");
    }

    void VekslInfo()
    {
        if (kort != null && kort.Synlig) kort.Skjul();
        else VisInfo();
    }

    void VisInfo()
    {
        if (kort == null) kort = new Infokort(hint.canvas.rootCanvas.transform);
        kort.Vis(kjeller.Samling.FinnVin(holdt.vinId), holdt, kjeller.Samling.AntallPaHytta(holdt.vinId));
    }

    string Nabo(string plass) => Plassregister.Naboer(plass).Select(p => p.Id).FirstOrDefault(ledige.Contains) ?? "";

    async Task SettInn(string plass, string ekstra)
    {
        if (plass != holdt.plass || ekstra != holdt.ekstraPlass) await Lagre(() => kjeller.Samling.FlyttAsync(holdt.id, plass, ekstra), "", plass);
        else
        {
            Slipp();
            hender.KomFra(Punkt(plass));
        }
    }

    string VelgUttak()
    {
        VisForslag(null, null, "");
        if (Ned(Handling.Tilbake)) velgerUttak = false;
        else if (Ned(Handling.Valg1)) _ = Lagre(() => kjeller.Samling.TaUtAsync(holdt.id, true), $"{Vinnavn(holdt)} er registrert som drukket.");
        else if (Ned(Handling.Valg2)) _ = Lagre(() => kjeller.Samling.TaUtAsync(holdt.id, false), $"{Vinnavn(holdt)} er fjernet fra samlingen.");
        else
        {
            Tilby(Handling.Valg1, "Drukket");
            Tilby(Handling.Valg2, "Fjernet av annen grunn");
            Tilby(Handling.Tilbake, "Avbryt");
            return $"Ta {Vinnavn(holdt)} ut av samlingen?";
        }
        return "";
    }

    /// <summary>Venter på lagringen. Går den galt, legges flasken tilbake der den sto.</summary>
    async Task Lagre(Func<Task<Resultat>> oppgave, string bekreftelse, string settesPa = null)
    {
        lagrer = true;              // før lagringen starter, for den kan bli ferdig med en gang
        Resultat r = await oppgave();
        lagrer = false;
        if (this == null) return;
        string gammel = holdt?.plass;
        if (holdt != null) Slipp();
        string satt = r.Ok ? settesPa : gammel;
        if (!string.IsNullOrEmpty(satt)) hender.KomFra(Punkt(satt));
        Meld(r.Ok ? bekreftelse : r.Feil);
    }

    // --- Felles -------------------------------------------------------------------------

    void SamlingEndret()
    {
        ledige.Clear();
        foreach (Plass p in kjeller.Samling.LedigePlasser()) ledige.Add(p.Id);
        if (holdt == null) return;

        Flaske na = kjeller.Samling.FinnFlaske(holdt.id);
        if (!lagrer && (na == null || na.versjon != holdt.versjon))
        {
            Slipp();
            Meld("Flasken er endret av noen andre.");
            return;
        }
        if (kort != null && kort.Synlig) VisInfo();         // noen andre kan ha rettet vinen
        // Plassen flasken kom fra, er ledig så lenge den er i hånden
        if (holdt.plass != "") ledige.Add(holdt.plass);
        if (holdt.ekstraPlass != "") ledige.Add(holdt.ekstraPlass);
    }

    /// <summary>Hvor plassen er i rommet, for hånden som strekker seg dit.</summary>
    Vector3 Punkt(string plass)
    {
        foreach (Vinskap s in skap)
            if (s.Plass(plass) is Transform t) return t.position;
        return kamera.position + kamera.forward * 0.5f;
    }

    bool Sikt(IEnumerable<string> blant, out Vinskap valgtSkap, out string plass)
    {
        valgtSkap = null;
        plass = null;
        var blikk = new Ray(kamera.position, kamera.forward);
        var kandidater = blant.ToList();
        float best = slingring;
        foreach (Vinskap s in skap)
        {
            if (!s.Sikt(blikk, rekkevidde, best, kandidater, out string id, out float avvik)) continue;
            best = avvik;
            valgtSkap = s;
            plass = id;
        }
        return plass != null;
    }

    /// <summary>Døra til skapet spilleren ser på. pekerPaBladet er sann når siktet er på selve døra.</summary>
    Skapdor DorISiktet(out bool pekerPaBladet)
    {
        pekerPaBladet = false;
        if (!Physics.Raycast(kamera.position, kamera.forward, out RaycastHit treff, rekkevidde,
                             Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return null;
        var dor = treff.collider.GetComponentInParent<Skapdor>();
        pekerPaBladet = dor != null && treff.collider is BoxCollider;
        return dor;
    }

    /// <summary>Åpner og lukker døra. Usann når spilleren ikke ser på en.</summary>
    bool Dorhint(Skapdor dor)
    {
        if (dor == null) return false;
        if (Ned(Handling.Bruk))
        {
            dor.Veksle();
            if (holdt == null && Physics.Raycast(kamera.position, kamera.forward, out RaycastHit treff, rekkevidde,
                                                 Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) hender.TaPa(treff.point);
        }
        Tilby(Handling.Bruk, dor.ErApen ? "Lukk vinskapet" : "Åpne vinskapet");
        return true;
    }

    void VisForslag(Vinskap s, string plass, string ekstra)
    {
        if (s == null)
        {
            if (forslag != null) forslag.gameObject.SetActive(false);
            return;
        }
        if (forslag == null)
        {
            forslag = Instantiate(flaskePrefab);
            forslag.name = "Flaskeforslag";
            forslag.VisSomForslag();
        }
        forslag.gameObject.SetActive(true);
        forslag.LeggPa(s.Plass(plass), ekstra == "" ? null : s.Plass(ekstra));
    }

    string Vinnavn(Flaske f)
    {
        Vin v = kjeller.Samling.FinnVin(f.vinId);
        return v.argang == 0 ? v.navn : $"{v.navn} {v.argang}";
    }

    void VisTekst(string tekst)
    {
        hint.text = tekst;
        hint.transform.parent.gameObject.SetActive(tekst != "");
    }

    void Meld(string tekst)
    {
        melding = tekst;
        meldingTil = tekst == "" ? 0f : Time.time + 4f;
    }
}
