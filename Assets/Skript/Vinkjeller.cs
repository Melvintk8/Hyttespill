using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Hytte.Kjeller;
using UnityEngine;

/// <summary>
/// Holder den ene vinsamlingen som skapene og menyen deler. Det skal være nøyaktig én i scenen.
/// </summary>
public class Vinkjeller : MonoBehaviour
{
    [Tooltip("På: bruker oppdiktede prøveviner i en egen fil. Av: bruker den ekte samlingen.")]
    [SerializeField] bool proveSamling = true;

    string iHanden = "";

    public Vinsamling Samling { get; private set; }
    public bool ErProve => proveSamling;
    /// <summary>Tom når samlingen er hentet uten problemer.</summary>
    public string Feil { get; private set; } = "";

    /// <summary>Kalles når samlingen er endret, og når en flaske løftes eller slippes.</summary>
    public event Action Endret;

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
        string sti = proveSamling
            ? Path.Combine(Application.persistentDataPath, "vinsamling_prove.json")
            : FilVinlager.Standardsti;
        Samling = new Vinsamling(new FilVinlager(sti), () => Environment.UserName);
        Samling.Endret += Varsle;
    }

    void OnDestroy()
    {
        Samling.Endret -= Varsle;
    }

    async void Start()
    {
        Resultat r = await Samling.HentAsync();
        Feil = r.Feil;
        if (r.Ok && proveSamling && Samling.Viner.Count == 0) await LagProveviner();
        if (Feil != "") Debug.LogError(Feil, this);
    }

    void Varsle() => Endret?.Invoke();

    async Task LagProveviner()
    {
        await Prove("Prøvevin rød", Vintype.Rodvin, 2019, "svart_1_foran_1", "svart_1_foran_2", "svart_1_foran_3", "svart_1_bak_1", "svart_1_bak_2", "samsung_1_1");
        await Prove("Prøvevin hvit", Vintype.Hvitvin, 2022, "samsung_2_1", "samsung_2_2", "samsung_2_3", "svart_4_foran_2", "svart_4_foran_3");
        await Prove("Prøvevin rosé", Vintype.Rose, 2023, "samsung_3_3", "samsung_3_4", "svart_5_foran_5");
        await Prove("Prøvevin musserende", Vintype.Musserende, 0, "samsung_bunn_1", "samsung_bunn_2", "svart_2_foran_1");
        // Den musserende flasken i det svarte skapet er bred og dekker to plasser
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
