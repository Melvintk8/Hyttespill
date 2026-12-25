using System.Collections.Generic;
using Hytte.Kjeller;
using UnityEngine;

/// <summary>
/// Viser flaskene fra samlingen på riktig plass i skapet. Ligger på roten av vinskapet sammen med Skapdor.
/// Skapet lagrer ingenting selv, og tegnes på nytt hver gang samlingen endres.
/// </summary>
[RequireComponent(typeof(Skapdor))]
public class Vinskap : MonoBehaviour
{
    [Tooltip("Skapet i Plassregister. Modellen er den samme for begge, med plasser som heter Plass_svart_ og så videre.")]
    [SerializeField] string skap = Plassregister.Hvitvinsskap;
    [SerializeField] Vinkjeller kjeller;
    [SerializeField] Flaskevisning flaskePrefab;

    const string Modellprefiks = Plassregister.Objektprefiks + Plassregister.Hvitvinsskap;

    readonly Dictionary<string, Transform> plasser = new Dictionary<string, Transform>();
    readonly Dictionary<string, Flaskevisning> flasker = new Dictionary<string, Flaskevisning>();

    public Skapdor Dor { get; private set; }
    public string Skap => skap;

    void Awake()
    {
        Dor = GetComponent<Skapdor>();
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith(Modellprefiks))
                plasser.Add(skap + t.name.Substring(Modellprefiks.Length), t);
    }

    void OnEnable()
    {
        kjeller.Endret += Oppdater;
        if (kjeller.Samling != null) Oppdater();
    }

    void OnDisable()
    {
        kjeller.Endret -= Oppdater;
    }

    /// <summary>Transformen til plassen, eller null når den ligger i et annet skap.</summary>
    public Transform Plass(string id) => plasser.TryGetValue(id, out Transform t) ? t : null;

    /// <summary>
    /// Finner plassen spilleren sikter på blant de som er oppgitt. Krever åpen dør, og at spilleren står foran skapet.
    /// Avvik er avstanden fra siktelinjen i meter.
    /// </summary>
    public bool Sikt(Ray blikk, float rekkevidde, float slingring, IEnumerable<string> blant, out string valgt, out float avvik)
    {
        valgt = null;
        avvik = slingring;
        // Lokal Y peker innover i skapet
        if (!Dor.HeltApen || Vector3.Dot(blikk.origin - transform.position, -transform.up) < 0.05f) return false;

        foreach (string id in blant)
        {
            Transform t = Plass(id);
            if (t == null) continue;
            Vector3 til = Siktepunkt(t, blikk.origin) - blikk.origin;
            float langs = Vector3.Dot(til, blikk.direction);
            if (langs < 0f || langs > rekkevidde) continue;
            float d = (til - blikk.direction * langs).magnitude;
            if (d >= avvik) continue;
            avvik = d;
            valgt = id;
        }
        return valgt != null;
    }

    /// <summary>Enden av flasken som vender mot spilleren.</summary>
    static Vector3 Siktepunkt(Transform t, Vector3 fra)
    {
        Vector3 bunn = t.position, topp = t.position - t.forward * Flaskevisning.Lengde;
        return (bunn - fra).sqrMagnitude < (topp - fra).sqrMagnitude ? bunn : topp;
    }

    void Oppdater()
    {
        var iBruk = new HashSet<string>();
        foreach (string plass in plasser.Keys)
        {
            Flaske f = kjeller.Samling.FlaskePa(plass);
            if (f == null || f.plass != plass || f.id == kjeller.FlaskeIHanden) continue;
            iBruk.Add(f.id);
            if (!flasker.TryGetValue(f.id, out Flaskevisning v))
            {
                v = Instantiate(flaskePrefab, transform);
                v.name = "Flaske_" + f.id;
                flasker.Add(f.id, v);
            }
            v.VisType(kjeller.Samling.FinnVin(f.vinId).type);
            v.LeggPa(plasser[plass], f.ekstraPlass == "" ? null : plasser[f.ekstraPlass]);
        }

        foreach (string id in new List<string>(flasker.Keys))
        {
            if (iBruk.Contains(id)) continue;
            Destroy(flasker[id].gameObject);
            flasker.Remove(id);
        }
    }
}
