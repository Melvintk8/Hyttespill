using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Menyen «Vinsamling». Ligger på Skjerm, og bygger resten av menyen når spillet starter.
/// Leser og endrer den samme samlingen som skapene, så de viser alltid det samme.
/// </summary>
public class Vinmeny : MonoBehaviour
{
    [SerializeField] Vinkjeller kjeller;
    [SerializeField] Forsteperson spiller;
    [SerializeField] Hand hand;

    InputAction apne, tilbake;
    GameObject rot, apneknapp, meldingsplate;
    RectTransform innhold, overliggende;
    Text undertittel, melding;
    float meldingTil;
    bool jobber, skriver, harSpurt;
    Side na, under;
    Vinoversikt oversikt;

    public Vinsamling Samling => kjeller.Samling;
    public Vinkjeller Kjeller => kjeller;
    public Bildearkiv Bilder { get; private set; }
    public bool ErApen => rot.activeSelf;

    /// <summary>En side i menyen. Lages på nytt hver gang den åpnes, bortsett fra oversikten.</summary>
    public abstract class Side
    {
        public GameObject Rot;
        /// <summary>Kalles når samlingen er endret.</summary>
        public virtual void Oppdater() { }
        /// <summary>Kalles når brukeren går tilbake. Usann når siden har tatt seg av det selv.</summary>
        public virtual bool KanLukkes() => true;
        /// <summary>Siden man kommer til. Null betyr oversikten.</summary>
        public Func<Side> Forrige;
    }

    void Awake()
    {
        Bilder = new Bildearkiv(() => kjeller.Bilder);
        apne = new InputAction(type: InputActionType.Button);
        foreach (string k in new[] { "<Keyboard>/m", "<Gamepad>/start" }) apne.AddBinding(k);
        tilbake = new InputAction(type: InputActionType.Button);
        foreach (string k in new[] { "<Keyboard>/escape", "<Gamepad>/buttonEast" }) tilbake.AddBinding(k);

        Ui.RettSkriftINettleser();
        Bygg();
        kjeller.Endret += SamlingEndret;
        kjeller.ModusEndret += ModusEndret;
        ModusEndret();
    }

    void OnEnable()
    {
        apne.Enable();
        tilbake.Enable();
    }

    void OnDisable()
    {
        apne.Disable();
        tilbake.Disable();
    }

    void OnDestroy()
    {
        kjeller.Endret -= SamlingEndret;
        kjeller.ModusEndret -= ModusEndret;
        apne.Dispose();
        tilbake.Dispose();
        Bilder.Tom();
    }

    void Update()
    {
        if (!ErApen)
        {
            if (apneknapp.activeSelf && apne.WasPressedThisFrame()) Apne();
            return;
        }
        if (Time.unscaledTime >= meldingTil) melding.text = kjeller.Feil;
        if (meldingsplate != null) meldingsplate.SetActive(melding.text != "");
        // Esc i et skrivefelt går bare ut av feltet
        if (tilbake.WasPressedThisFrame() && !jobber && !skriver) Tilbake();
    }

    void LateUpdate()
    {
        GameObject felt = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        skriver = felt != null && felt.TryGetComponent(out InputField f) && f.isFocused;
    }

    void Bygg()
    {
        bool liten = Beroring.Aktiv;
        if (liten) gameObject.AddComponent<Beroring>().Koble(spiller, hand);
        Button knapp = Ui.Knapp(transform, liten ? "Vinsamling" : "M   Vinsamling", Apne, new Color(0.10f, 0.06f, 0.05f, 0.85f), -1f, 60f, Ui.Liten);
        apneknapp = knapp.gameObject;
        var plass = (RectTransform)knapp.transform;
        plass.anchorMin = plass.anchorMax = plass.pivot = Vector2.one;
        plass.anchoredPosition = new Vector2(-32f, -32f);
        var fitter = apneknapp.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Image bak = Ui.Boks("Vinmeny", transform, new Color(0.02f, 0.01f, 0.01f, 0.75f), false);
        Ui.Fyll(bak);
        rot = bak.gameObject;
        Image panel = Ui.Boks("Panel", bak.transform, Ui.Bakgrunn);
        if (liten) Ui.Kolonne(Ui.Fyll(panel), 12f, 20, 14);
        else Ui.Kolonne(Ui.Fyll(panel, 60f, 44f, 60f, 44f), 28f, 44, 32);

        RectTransform topp = Ui.Rad(Ui.Mal(Ui.Ny("Topp", panel.transform), -1f, liten ? 64f : 76f), 20f);
        Ui.Skrift(topp, "Vinsamling", liten ? Ui.Stor : Ui.Tittel, Ui.Lys, TextAnchor.MiddleLeft, true).horizontalOverflow = HorizontalWrapMode.Overflow;
        undertittel = Ui.Skrift(topp, "", Ui.Vanlig, Ui.Gull);
        undertittel.horizontalOverflow = HorizontalWrapMode.Overflow;
        if (liten) Ui.Mal(Ui.Ny("Luft", topp), -1f, 10f, 1f);
        else melding = Ui.Mal(Ui.Skrift(topp, "", Ui.Liten, Ui.Lys, TextAnchor.MiddleRight), -1f, 76f, 1f);
        Ui.Knapp(topp, "Mat og vin", () => GaTil(() => new Vinmat(this)));
        Ui.Knapp(topp, "Legg til vin", () => GaTil(() => new Vinskjema(this, null)), Ui.Vinrod);
        Ui.Knapp(topp, "Mer", VisMer);
        Ui.Knapp(topp, "Lukk", Lukk);
        innhold = Ui.Mal(Ui.Ny("Innhold", panel.transform), -1f, -1f, 1f, 1f);

        overliggende = Ui.Fyll(Ui.Ny("Overliggende", bak.transform));
        if (liten)
        {
            // Toppen har ikke plass til meldinger på en liten skjerm, så de vises nederst, over alt annet
            Image plate = Ui.Boks("Melding", bak.transform, Ui.Vinrod);
            plate.raycastTarget = false;
            RectTransform p = Ui.Kolonne(plate, 0f, 32, 16);
            p.anchorMin = p.anchorMax = p.pivot = new Vector2(0.5f, 0f);
            p.anchoredPosition = new Vector2(0f, 20f);
            p.sizeDelta = new Vector2(900f, 0f);
            plate.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            melding = Ui.Skrift(p, "", Ui.Vanlig, Ui.Lys, TextAnchor.MiddleCenter);
            meldingsplate = plate.gameObject;
        }
        rot.SetActive(false);
    }

    // --- Åpne, lukke og bytte side ------------------------------------------------------

    public void Apne()
    {
        if (ErApen || !apneknapp.activeSelf) return;
        spiller.enabled = hand.enabled = false;         // spilleren står stille, og musa blir fri
        apneknapp.SetActive(false);
        rot.SetActive(true);
        rot.transform.SetAsLastSibling();
        Bytt(oversikt ??= new Vinoversikt(this));
        TilbyRydding();
    }

    public void Lukk()
    {
        if (!ErApen || jobber) return;
        if (under != null) Bytt(under);                 // først tilbake til skjemaet, så ingenting går tapt
        if (na != null && !na.KanLukkes()) return;
        Skjul();
        StartCoroutine(SlippSpilleren());
    }

    void Skjul()
    {
        LukkValg();
        Forlat(na);
        Forlat(under);
        na = under = null;
        rot.SetActive(false);
    }

    /// <summary>Venter til neste bilde, så trykket som lukket menyen ikke også brukes i rommet.</summary>
    IEnumerator SlippSpilleren()
    {
        yield return null;
        ModusEndret();
    }

    void ModusEndret()
    {
        bool klar = kjeller.Na == Vinkjeller.Modus.Delt || kjeller.Na == Vinkjeller.Modus.Prove;
        if (!klar && ErApen) Skjul();
        if (!klar) { Bilder.Tom(); harSpurt = false; }
        if (ErApen) return;
        apneknapp.SetActive(klar);
        spiller.enabled = hand.enabled = klar;
    }

    public RectTransform NySide(string navn) => Ui.Fyll(Ui.Ny(navn, innhold));

    public void Bytt(Side side)
    {
        LukkValg();
        if (na != side) Forlat(na);
        if (under != side) Forlat(under);
        under = null;
        na = side;
        na.Rot.SetActive(true);
        SamlingEndret();
    }

    /// <summary>For knappene i toppen: lar et skjema med endringer spørre først.</summary>
    void GaTil(Func<Side> side)
    {
        if (under != null) Bytt(under);
        if (na.KanLukkes()) Bytt(side());
    }

    /// <summary>Viser en side oppå denne. Tilbake kommer hit igjen, med alt som var skrevet inn.</summary>
    public void VisOver(Side side)
    {
        under = na;
        under.Rot.SetActive(false);
        na = side;
        SamlingEndret();
    }

    void Forlat(Side side)
    {
        if (side == null) return;
        side.Rot.SetActive(false);
        if (side != oversikt) Destroy(side.Rot);
    }

    /// <summary>Går ett steg tilbake: lukker et valg, går til forrige side eller lukker menyen.</summary>
    public void Tilbake()
    {
        if (overliggende.childCount > 0) LukkValg();
        else if (under != null) Bytt(under);
        else if (na == oversikt) Lukk();
        else if (na.KanLukkes()) GaTilbake();
    }

    /// <summary>Spør før et skjema med endringer lukkes. Gir usann, så svaret avgjør.</summary>
    public bool SporOmForkast()
    {
        Velg("Forkaste det du har skrevet?", "", ("Fortsett å skrive", null), ("Forkast", GaTilbake));
        return false;
    }

    public void GaTilbake() => Bytt(na?.Forrige?.Invoke() ?? oversikt);

    void SamlingEndret()
    {
        if (!ErApen)
        {
            // Flasker i feil skap vises ikke riktig i rommet, så menyen åpnes og spør, én gang per innlogging
            if (harSpurt || !apneknapp.activeSelf || kjeller.FlaskeIHanden != "" || Samling.FeilPlassert.Count == 0) return;
            harSpurt = true;
            Apne();
            return;
        }
        List<Vin> viner = Samling.Viner;
        int flasker = viner.Sum(v => Samling.AntallPaHytta(v.id)), sorter = viner.Count(v => Samling.AntallPaHytta(v.id) > 0);
        undertittel.text = $"{flasker} {(flasker == 1 ? "flaske" : "flasker")}, {sorter} {(sorter == 1 ? "vin" : "viner")}" +
                           (kjeller.ErProve ? "   Prøvesamling" : "");
        na?.Oppdater();
    }

    // --- Meldinger og valg --------------------------------------------------------------

    public void Meld(string tekst, float sekunder = 6f)
    {
        melding.text = tekst;
        meldingTil = Time.unscaledTime + sekunder;
    }

    /// <summary>Kjører en lagring mens resten av menyen er låst. etter kalles bare når den gikk bra.</summary>
    public async void Kjor(Func<Task<Resultat>> oppgave, string bekreftelse, Action<Resultat> etter = null, Action<Resultat> feilet = null)
    {
        if (jobber) return;
        jobber = true;
        LukkValg();
        Image sperre = Ui.Boks("Lagrer", rot.transform, new Color(0f, 0f, 0f, 0.35f), false);
        Ui.Fyll(sperre);
        Meld("Lagrer …");
        Resultat r = null;
        string feil = "";
        try { r = await oppgave(); }
        catch (LagringsFeil e) { feil = e.Message; }
        finally
        {
            jobber = false;
            if (sperre != null) Destroy(sperre.gameObject);
        }
        if (this == null || !ErApen) return;
        if (r != null && r.Ok)
        {
            Meld(bekreftelse);
            etter?.Invoke(r);
            return;
        }
        Meld(r != null ? r.Feil : feil, 12f);
        if (r != null) feilet?.Invoke(r);
    }

    public void LukkValg() => Ui.Tom(overliggende);

    /// <summary>Et vindu med valg under hverandre. Trykk utenfor lukker det.</summary>
    public void Velg(string tittel, string forklaring, params (string tekst, Action trykk)[] valg)
    {
        LukkValg();
        Image bak = Ui.Boks("Valg", overliggende, new Color(0f, 0f, 0f, 0.6f), false);
        Ui.Fyll(bak);
        bak.gameObject.AddComponent<Button>().onClick.AddListener(LukkValg);

        Image kort = Ui.Boks("Kort", bak.transform, Ui.Flate);
        float hoyde = 170f + (forklaring == "" ? 0f : 90f) + valg.Length * 76f;
        kort.rectTransform.sizeDelta = new Vector2(720f, Mathf.Min(hoyde, ((RectTransform)transform).rect.height - (Beroring.Aktiv ? 30f : 220f)));
        Ui.Kolonne(kort, 20f, 40, 32);
        Ui.Mal(Ui.Skrift(kort.transform, tittel, Ui.Stor, Ui.Lys, TextAnchor.MiddleLeft, true), -1f, 48f);
        if (forklaring != "") Ui.Mal(Ui.Skrift(kort.transform, forklaring, Ui.Vanlig, Ui.Dempet, TextAnchor.UpperLeft), -1f, 70f);
        RectTransform liste = Ui.Rull(kort.transform, 12f, out ScrollRect rull);
        Ui.Mal(rull, -1f, -1f, 1f, 1f);
        foreach ((string tekst, Action trykk) in valg)
        {
            Action t = trykk;
            Ui.Knapp(liste, tekst, () => { LukkValg(); t?.Invoke(); });
        }
    }

    // --- Mer ----------------------------------------------------------------------------

    void VisMer()
    {
        bool prove = kjeller.ErProve;
        var valg = new List<(string, Action)>
        {
            ("Siste hendelser", () => GaTil(() => new Vinhistorikk(this))),
            ("Hent liste fra Vivino", HentVivino),
            ("Hent flaskebilder", HentBilder),
            ("Lagre sikkerhetskopi", Sikkerhetskopier),
            (prove ? "Logg inn på den ekte samlingen" : "Logg ut", kjeller.LoggUt)
        };
        if (Samling.FeilPlassert.Count > 0) valg.Insert(0, ("Flytt flasker til riktig skap", TilbyRydding));
        if (!Bildefil.KanVelge) valg.RemoveAll(v => v.Item2 == HentVivino || v.Item2 == HentBilder);
        if (!Application.isMobilePlatform && !Application.isEditor && !Nettleser.Aktiv) valg.Add(("Avslutt spillet", Application.Quit));
        Velg("Mer", prove ? "Du ser på oppdiktede prøveviner." : $"Logget inn som {kjeller.Innlogging.Navn} ({kjeller.Innlogging.Epost}).", valg.ToArray());
    }

    /// <summary>Spør om flasker i feil skap skal flyttes. Gjør ingenting når alle står riktig.</summary>
    public void TilbyRydding()
    {
        int antall = Samling.FeilPlassert.Count;
        if (antall == 0) return;
        int uten = Samling.UtenPlass.Count;
        Velg("Flytt flasker til riktig skap?", $"{antall} {(antall == 1 ? "flaske er" : "flasker er")} registrert i feil skap. Rødvin flyttes til rødvinsskapet, og resten til hvitvinsskapet.",
            ("Flytt", () => Kjor(() => Samling.RyddSkapeneAsync(n => Meld($"Flytter flasker: {n} er ferdig …", 30f)), "Flaskene er flyttet.", _ =>
            {
                int nye = Samling.UtenPlass.Count - uten;
                if (nye > 0) Meld($"Flaskene er flyttet, men {nye} fikk ikke plass. De står uten fast plass.", 12f);
            })),
            ("Senere", null));
    }

    async void HentVivino()
    {
        try
        {
            byte[] fil = await Bildefil.VelgListeAsync();
            if (fil == null || this == null || !ErApen || jobber) return;
            VisVivino(fil);
        }
        catch (LagringsFeil e) { if (this != null) Meld(e.Message, 12f); }
    }

    void VisVivino(byte[] fil)
    {
        List<Vivinovin> liste = Vivino.Les(fil);
        GaTil(() => new Vivinoside(this, liste));
    }

    async void HentBilder()
    {
        try
        {
            byte[] fil = await Bildefil.VelgBildepakkeAsync();
            if (fil == null || this == null || !ErApen || jobber) return;
            VisBildepakke(fil);
        }
        catch (LagringsFeil e) { if (this != null) Meld(e.Message, 12f); }
    }

    void VisBildepakke(byte[] fil)
    {
        List<Pakkebilde> pakke = Bildepakke.Les(fil);
        var (nye, harBilde, mangler) = Bildepakke.Plan(Samling, pakke);
        string tekst = nye == 0 ? "Ingen viner får nytt bilde." : $"{nye} {(nye == 1 ? "vin" : "viner")} får bilde.";
        if (harBilde > 0) tekst += $" {harBilde} har bilde fra før, og beholder det.";
        if (mangler > 0) tekst += $" {mangler} av bildene hører til viner som ikke er registrert.";
        if (nye == 0) { Velg("Flaskebilder", tekst, ("Ferdig", null)); return; }
        Velg("Flaskebilder", tekst,
            ("Legg inn bildene", () => Kjor(() => Bildepakke.LeggInnAsync(Samling, kjeller.Bilder, pakke, n => Meld($"Lagrer {n} av {nye} bilder …", 30f)),
                nye == 1 ? "1 bilde er lagt inn." : $"{nye} bilder er lagt inn.")),
            ("Avbryt", null));
    }

    void Sikkerhetskopier()
    {
        try
        {
            if (Nettleser.Aktiv)
            {
                string fil = (kjeller.ErProve ? "provesamling " : "vinsamling ") + DateTime.Now.ToString("yyyy-MM-dd HHmmss");
                Velg("Lagre sikkerhetskopi", "Filen havner blant nedlastingene dine. Flaskebildene er ikke med.",
                    ("Regneark", () => Nettleser.LastNed(fil + ".csv", "\uFEFF" + Samling.EksporterCsv().TrimStart('\uFEFF'), "text/csv")),
                    ("Full kopi", () => Nettleser.LastNed(fil + ".json", Samling.EksporterJson(), "application/json")),
                    ("Ferdig", null));
                return;
            }
            bool telefon = Application.isMobilePlatform;
            string dokumenter = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            // På Mac gir Unity hjemmemappen i stedet for Dokumenter
            if (!telefon && Path.GetFileName(dokumenter) != "Documents" && Directory.Exists(Path.Combine(dokumenter, "Documents"))) dokumenter = Path.Combine(dokumenter, "Documents");
            string mappe = Path.Combine(telefon ? Application.persistentDataPath : dokumenter, "Vinsamling");
            Directory.CreateDirectory(mappe);
            string navn = Path.Combine(mappe, (kjeller.ErProve ? "provesamling " : "vinsamling ") + DateTime.Now.ToString("yyyy-MM-dd HHmmss"));
            File.WriteAllText(navn + ".json", Samling.EksporterJson(), new UTF8Encoding(false));
            File.WriteAllText(navn + ".csv", Samling.EksporterCsv(), new UTF8Encoding(false));
            Velg("Sikkerhetskopien er lagret", "Den ligger i Vinsamling i Dokumenter: en full kopi og et regneark. Flaskebildene er ikke med.",
                telefon ? new (string, Action)[] { ("Ferdig", null) } : new (string, Action)[] { ("Vis mappen", () => Application.OpenURL(new Uri(mappe).AbsoluteUri)), ("Ferdig", null) });
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Meld("Fikk ikke lagret sikkerhetskopien. " + e.Message);
        }
    }

    // --- Tekster som flere sider bruker -------------------------------------------------

    public static string Navn(Vin v) => v.argang == 0 ? v.navn : $"{v.navn} {v.argang}";

    public static string Sted(Flaske f)
    {
        Plass p = Plassregister.Finn(f.plass);
        if (p == null) return "Uten fast plass";
        return f.ekstraPlass == "" ? p.Visningsnavn : $"{p.Visningsnavn} og {Plassregister.Finn(f.ekstraPlass).Nr}";
    }

    public static string Slatt(params string[] deler) => string.Join(", ", deler.Where(d => !string.IsNullOrEmpty(d)));
}
