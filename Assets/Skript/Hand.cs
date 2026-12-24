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

    InputAction bruk, tilbake, taUt, bred, info, valg1, valg2;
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
        bruk = Knapp("<Keyboard>/e", "<Mouse>/leftButton", "<Gamepad>/buttonSouth");
        tilbake = Knapp("<Keyboard>/q", "<Mouse>/rightButton", "<Gamepad>/buttonNorth");
        taUt = Knapp("<Keyboard>/f", "<Gamepad>/buttonWest");
        bred = Knapp("<Keyboard>/b", "<Gamepad>/rightShoulder");
        info = Knapp("<Keyboard>/i", "<Gamepad>/dpad/up");
        valg1 = Knapp("<Keyboard>/1", "<Keyboard>/numpad1", "<Gamepad>/dpad/left");
        valg2 = Knapp("<Keyboard>/2", "<Keyboard>/numpad2", "<Gamepad>/dpad/right");
        skap = FindObjectsByType<Vinskap>();
    }

    static InputAction Knapp(params string[] knapper)
    {
        var a = new InputAction(type: InputActionType.Button);
        foreach (string k in knapper) a.AddBinding(k);
        return a;
    }

    InputAction[] Alle => new[] { bruk, tilbake, taUt, bred, info, valg1, valg2 };

    void OnEnable()
    {
        foreach (InputAction a in Alle) a.Enable();
        kjeller.Endret += SamlingEndret;
        if (kjeller.Samling != null) SamlingEndret();       // noe kan være endret i menyen
    }

    void OnDisable()
    {
        foreach (InputAction a in Alle) a.Disable();
        kjeller.Endret -= SamlingEndret;
        if (hint != null) VisTekst("");
        if (hint != null) kort?.Skjul();
    }

    void OnDestroy()
    {
        foreach (InputAction a in Alle) a.Dispose();
    }

    void Update()
    {
        // Klikket som låser musa igjen etter Esc, skal ikke gjøre noe mer
        bool last = Cursor.lockState == CursorLockMode.Locked;
        bool klar = last && varLast && !lagrer;
        varLast = last;
        if (!klar)
        {
            VisForslag(null, null, "");
            VisTekst(Time.time < meldingTil ? melding : "");
            return;
        }

        string tekst = holdt == null ? TomHand() : velgerUttak ? VelgUttak() : FullHand();
        if (kjeller.Feil != "") tekst = tekst == "" ? kjeller.Feil : kjeller.Feil + "\n" + tekst;
        VisTekst(Time.time < meldingTil ? melding : tekst);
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
                    if (bruk.WasPressedThisFrame()) Lofte(f);
                    return $"{Vinnavn(f)}\n{Plassregister.Finn(f.plass).Visningsnavn}\nE  Ta flasken";
                }
            }
        }
        return Dorhint(dor);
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
        if (tilbake.WasPressedThisFrame())
        {
            string hjem = holdt.plass;
            Slipp();
            hender.KomFra(Punkt(hjem));
            return "";
        }
        if (taUt.WasPressedThisFrame())
        {
            velgerUttak = true;
            return "";
        }
        if (bred.WasPressedThisFrame()) holdtErBred = !holdtErBred;
        if (info.WasPressedThisFrame()) VekslInfo();

        string felles = $"\nI  {(kort != null && kort.Synlig ? "Skjul info" : "Info og mat")}    Q  Sett tilbake    F  Ta ut av samlingen    B  {(holdtErBred ? "Vanlig flaske" : "Bred flaske, to plasser")}";
        Skapdor dor = DorISiktet(out bool pekerPaBladet);
        if (!pekerPaBladet && Sikt(ledige.Where(p => !holdtErBred || Nabo(p) != ""), out Vinskap s, out string plass))
        {
            string ekstra = holdtErBred ? Nabo(plass) : "";
            VisForslag(s, plass, ekstra);
            if (bruk.WasPressedThisFrame())
            {
                _ = SettInn(plass, ekstra);
                return "";
            }
            return $"{Plassregister.Finn(plass).Visningsnavn}\nE  Sett inn {Vinnavn(holdt)}{felles}";
        }
        VisForslag(null, null, "");
        string d = Dorhint(dor);
        return (d == "" ? Vinnavn(holdt) : d) + felles;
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
        if (tilbake.WasPressedThisFrame()) velgerUttak = false;
        else if (valg1.WasPressedThisFrame()) _ = Lagre(() => kjeller.Samling.TaUtAsync(holdt.id, true), $"{Vinnavn(holdt)} er registrert som drukket.");
        else if (valg2.WasPressedThisFrame()) _ = Lagre(() => kjeller.Samling.TaUtAsync(holdt.id, false), $"{Vinnavn(holdt)} er fjernet fra samlingen.");
        else return $"Ta {Vinnavn(holdt)} ut av samlingen?\n1  Drukket    2  Fjernet av annen grunn    Q  Avbryt";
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

    string Dorhint(Skapdor dor)
    {
        if (dor == null) return "";
        if (bruk.WasPressedThisFrame())
        {
            dor.Veksle();
            if (holdt == null && Physics.Raycast(kamera.position, kamera.forward, out RaycastHit treff, rekkevidde,
                                                 Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) hender.TaPa(treff.point);
        }
        return dor.ErApen ? "E  Lukk vinskapet" : "E  Åpne vinskapet";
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
