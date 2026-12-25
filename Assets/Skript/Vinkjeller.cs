using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Hytte.Kjeller;
using UnityEngine;

/// <summary>
/// Holder den ene vinsamlingen som skapene og menyen deler. Det skal være nøyaktig én i scenen.
/// Samlingen ligger i Firestore og krever innlogging. Prøvesamlingen ligger i en fil på maskinen.
/// </summary>
public class Vinkjeller : MonoBehaviour
{
    public enum Modus { Starter, MaLoggeInn, Delt, Prove }

    [Tooltip("På: hopper over innloggingen og bruker oppdiktede prøveviner. Av: spør etter innlogging.")]
    [SerializeField] bool proveSamling;
    [Tooltip("Hvor ofte spillet ser etter endringer fra andre, i sekunder. Hver sjekk bruker én lesing av gratiskvoten.")]
    [SerializeField] float sjekkHvert = 10f;

    string iHanden = "", prosjektId = "";
    float nesteSjekk;
    bool sjekker;

    /// <summary>Tom samling til noen har logget inn eller valgt prøveviner.</summary>
    public Vinsamling Samling { get; private set; }
    public FirebaseInnlogging Innlogging { get; private set; }
    /// <summary>Flaskebildene som hører til samlingen. Null til samlingen er klar.</summary>
    public IBildelager Bilder { get; private set; }
    public Modus Na { get; private set; } = Modus.Starter;
    public bool ErProve => Na == Modus.Prove;
    /// <summary>Tom når samlingen er hentet uten problemer.</summary>
    public string Feil { get; private set; } = "";

    /// <summary>Kalles når samlingen er endret, og når en flaske løftes eller slippes.</summary>
    public event Action Endret;
    public event Action ModusEndret;

    /// <summary>Flasken spilleren holder. Den står fortsatt på plassen sin i samlingen til den er satt ned et nytt sted.</summary>
    public string FlaskeIHanden
    {
        get => iHanden;
        set
        {
            if (iHanden == value) return;
            iHanden = value;
            Endret?.Invoke();
        }
    }

    void Awake()
    {
        Bruk(new Vinsamling(new IngenLager(), () => ""));
        FirebaseOppsett oppsett = FirebaseOppsett.Les();
        if (oppsett == null) return;
        Innlogging = new FirebaseInnlogging(new UnityNett(), oppsett.apiNokkel, Path.Combine(Application.persistentDataPath, "innlogging.json"));
        prosjektId = oppsett.prosjektId;
    }

    void OnDestroy()
    {
        Samling.Endret -= Varsle;
    }

    async void Start()
    {
        if (proveSamling) await BrukProveAsync();
        else if (Innlogging != null && Innlogging.ErInnlogget && Innlogging.Navn != "") await BrukDeltAsync();
        else Sett(Modus.MaLoggeInn);
    }

    void Update()
    {
        if (Na == Modus.Delt && !sjekker && Time.unscaledTime >= nesteSjekk) SeEtterNytt();
    }

    async void SeEtterNytt()
    {
        sjekker = true;
        await HentAsync();
        nesteSjekk = Time.unscaledTime + sjekkHvert;
        sjekker = false;
    }

    /// <summary>Bytter til den delte samlingen. Krever at noen er logget inn.</summary>
    public async Task BrukDeltAsync()
    {
        nesteSjekk = Time.unscaledTime + sjekkHvert;
        Bilder = new FirestoreBildelager(new UnityNett(), prosjektId, Innlogging.TokenAsync, () => Innlogging.BrukerId, Bildemappe("bilder"));
        Bruk(new Vinsamling(new FirestoreVinlager(new UnityNett(), prosjektId, Innlogging.TokenAsync, () => Innlogging.BrukerId), () => Innlogging.Navn));
        Sett(Modus.Delt);
        await HentAsync();
    }

    public async Task BrukProveAsync()
    {
        Bilder = new FilBildelager(Bildemappe("bilder_prove"));
        Bruk(new Vinsamling(new FilVinlager(Path.Combine(Application.persistentDataPath, "vinsamling_prove.json")), () => Nettleser.Aktiv ? "Prøve" : Environment.UserName));
        Sett(Modus.Prove);
        await HentAsync();
        if (Feil == "" && Samling.Viner.Count == 0) await LagProveviner();
    }

    async Task HentAsync()
    {
        Vinsamling hentes = Samling;
        Resultat r = await hentes.HentAsync();
        if (this == null || hentes != Samling) return;
        if (r.Feil != "" && r.Feil != Feil) Debug.LogWarning(r.Feil, this);
        Feil = r.Feil;
        // Innloggingen kan være trukket tilbake mens spillet er i gang
        if (Na == Modus.Delt && !Innlogging.ErInnlogget)
        {
            Bruk(new Vinsamling(new IngenLager(), () => ""));
            Sett(Modus.MaLoggeInn);
        }
    }

    void Bruk(Vinsamling ny)
    {
        if (Samling != null) Samling.Endret -= Varsle;
        Samling = ny;
        Samling.Endret += Varsle;
        Feil = "";
        Varsle();
    }

    static string Bildemappe(string navn) => Path.Combine(Application.persistentDataPath, navn);

    /// <summary>Logger ut på denne maskinen, eller går ut av prøvesamlingen.</summary>
    public void LoggUt()
    {
        FlaskeIHanden = "";
        if (Na == Modus.Delt) Innlogging.LoggUt();
        Bruk(new Vinsamling(new IngenLager(), () => ""));
        Sett(Modus.MaLoggeInn);
    }

    void Sett(Modus m)
    {
        Na = m;
        ModusEndret?.Invoke();
    }

    void Varsle() => Endret?.Invoke();

    class IngenLager : IVinlager
    {
        public Task<Samlingsdata> HentAsync() => Task.FromResult(new Samlingsdata());
        public Task<Samlingsdata> SkrivAsync(Endringssett e) => Task.FromException<Samlingsdata>(new LagringsFeil("Ingen er logget inn."));
    }

    async Task LagProveviner()
    {
        await Prove("Prøvevin rød", Vintype.Rodvin, 2019, "rodvin_1_foran_1", "rodvin_1_foran_2", "rodvin_1_foran_3", "rodvin_1_bak_1", "rodvin_1_bak_2", "rodvin_4_foran_3");
        await Prove("Prøvevin hvit", Vintype.Hvitvin, 2022, "svart_1_foran_1", "svart_1_foran_2", "svart_1_foran_3", "svart_4_foran_2", "svart_4_foran_3");
        await Prove("Prøvevin rosé", Vintype.Rose, 2023, "svart_3_foran_3", "svart_3_foran_4", "svart_5_foran_5");
        await Prove("Prøvevin musserende", Vintype.Musserende, 0, "svart_7_foran_1", "svart_7_foran_2", "svart_2_foran_1");
        // Den ene musserende flasken er bred og dekker to plasser
        Flaske bred = Samling.FlaskePa("svart_2_foran_1");
        if (bred != null) await Samling.FlyttAsync(bred.id, "svart_2_foran_1", "svart_2_foran_2");
    }

    async Task Prove(string navn, Vintype type, int argang, params string[] plasser)
    {
        Resultat r = await Samling.RegistrerVinAsync(new Vin { navn = navn, type = type, argang = argang },
            new NyeFlasker { antall = plasser.Length, plasser = plasser.ToList() });
        if (!r.Ok) Feil = r.Feil;
    }
}
