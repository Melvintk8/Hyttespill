using UnityEngine;

/// <summary>
/// Hendene som synes i førsteperson. Ligger på Spiller. De svinger når spilleren går, strekker seg mot det som
/// tas på, og høyre hånd holder flasken. Hand bestemmer hva som skjer, og denne viser det bare.
/// </summary>
[RequireComponent(typeof(Forsteperson))]
public class Hender : MonoBehaviour
{
    [Header("Koblinger")]
    [SerializeField] Transform kamera;
    [Tooltip("Forelderen til begge hendene. Skjules mens spilleren står stille i en meny.")]
    [SerializeField] GameObject rot;
    [SerializeField] Transform hoyre;
    [SerializeField] Transform venstre;
    [SerializeField] SkinnedMeshRenderer hoyreFlate;
    [Tooltip("Der flasken ligger når høyre hånd holder den.")]
    [SerializeField] Transform flaskegrep;

    [Header("Plassering foran kameraet")]
    [SerializeField] Vector3 hvile = new Vector3(0.23f, -0.25f, 0.36f);
    [SerializeField] Vector3 hvilevinkel = new Vector3(4f, -16f, -24f);
    [SerializeField] Vector3 holder = new Vector3(0.27f, -0.25f, 0.36f);
    [SerializeField] Vector3 holdervinkel = new Vector3(-6f, -18f, -80f);

    [Header("Bevegelse")]
    [SerializeField] float sving = 0.014f;
    [SerializeField] float stegPerMeter = 1.5f;
    [Tooltip("Hvor langt fra øynene hånden kan strekke seg, i meter.")]
    [SerializeField] float rekkevidde = 0.75f;

    const float Handlengde = 0.17f;
    static readonly Vector3 Skulder = new Vector3(0.20f, -0.32f, -0.05f);

    Forsteperson spiller;
    CharacterController kropp;
    int grep, strekk;
    float gatt, fart, holdt, inntrukket;
    Vector3 mal;
    float tid, varighet;
    bool framOgTilbake;
    Vector2 treghet;
    Quaternion forrige;

    /// <summary>Forelderen til flasken som holdes.</summary>
    public Transform Flaskegrep => flaskegrep;
    public bool Holder { get; set; }

    void Awake()
    {
        spiller = GetComponent<Forsteperson>();
        kropp = GetComponent<CharacterController>();
        grep = hoyreFlate.sharedMesh.GetBlendShapeIndex("Grep");
        strekk = hoyreFlate.sharedMesh.GetBlendShapeIndex("Strekk");
        forrige = kamera.rotation;
        rot.SetActive(false);
    }

    /// <summary>Strekker høyre hånd ut mot et punkt og trekker den tilbake, for eksempel når en dør åpnes.</summary>
    public void TaPa(Vector3 punkt) => Strekk(punkt, 0.55f, true);

    /// <summary>Hånden starter ved punktet og kommer tilbake til spilleren, for eksempel med en flaske fra hylla.</summary>
    public void KomFra(Vector3 punkt) => Strekk(punkt, 0.45f, false);

    void Strekk(Vector3 punkt, float sekunder, bool begge)
    {
        mal = punkt;
        varighet = tid = sekunder;
        framOgTilbake = begge;
    }

    void LateUpdate()
    {
        if (rot.activeSelf != spiller.enabled) rot.SetActive(spiller.enabled);
        float dt = Time.deltaTime;
        if (!spiller.enabled || dt <= 0f) return;

        // Gangen: hendene svinger annenhver gang, og roer seg når spilleren stopper
        Vector3 v = kropp.velocity;
        v.y = 0f;
        fart = Mathf.Lerp(fart, Mathf.Clamp01(v.magnitude / 1.6f), 1f - Mathf.Exp(-8f * dt));
        gatt += v.magnitude * dt * stegPerMeter * Mathf.PI;
        float pust = Mathf.Sin(Time.time * 1.5f) * 0.0022f;

        // Hendene henger litt etter når spilleren snur seg
        Vector3 vri = (Quaternion.Inverse(forrige) * kamera.rotation).eulerAngles;
        forrige = kamera.rotation;
        var snudd = new Vector2(Mathf.DeltaAngle(0f, vri.y), Mathf.DeltaAngle(0f, vri.x)) / dt;
        treghet = Vector2.Lerp(treghet, Vector2.ClampMagnitude(snudd * 0.00012f, 0.03f), 1f - Mathf.Exp(-10f * dt));

        // Nær en vegg trekkes hendene inn, så de ikke går gjennom den
        bool nar = Physics.SphereCast(kamera.position, 0.06f, kamera.forward, out RaycastHit treff, 0.65f,
                                      Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        inntrukket = Mathf.Lerp(inntrukket, nar ? Mathf.Clamp01((0.65f - treff.distance) / 0.4f) : 0f, 1f - Mathf.Exp(-10f * dt));

        holdt = Mathf.MoveTowards(holdt, Holder ? 1f : 0f, dt / 0.18f);
        if (tid > 0f) tid -= dt;
        float ut = 0f;
        if (tid > 0f)
        {
            float t = 1f - tid / varighet;
            ut = framOgTilbake ? Mathf.Sin(t * Mathf.PI) : 1f - Mathf.SmoothStep(0f, 1f, t);
        }

        float h = Mathf.SmoothStep(0f, 1f, holdt);
        Vector3 sted = Vector3.Lerp(hvile, holder, h) + Felles(1f, pust);
        Quaternion vinkel = Quaternion.Slerp(Quaternion.Euler(hvilevinkel), Quaternion.Euler(holdervinkel), h);
        if (ut > 0f)
        {
            // Målet er der fingertuppene eller flasken skal være, så håndleddet stopper før
            Vector3 lokalt = kamera.InverseTransformPoint(mal);
            lokalt = Vector3.ClampMagnitude(lokalt, rekkevidde);
            Vector3 retning = (lokalt - Skulder).normalized;       // armen kommer fra skulderen, ikke fra øynene
            sted = Vector3.Lerp(sted, lokalt - retning * Handlengde, ut);
            if (!Holder) vinkel = Quaternion.Slerp(vinkel, Quaternion.LookRotation(retning) * Quaternion.Euler(0f, 0f, -35f), ut);
        }
        hoyre.localPosition = sted;
        hoyre.localRotation = vinkel;

        Vector3 v0 = hvile + Felles(-1f, pust);
        venstre.localPosition = new Vector3(-v0.x + 2f * treghet.x * -1f, v0.y, v0.z);
        venstre.localRotation = Quaternion.Euler(hvilevinkel.x, -hvilevinkel.y, -hvilevinkel.z);

        hoyreFlate.SetBlendShapeWeight(grep, 100f * h);
        hoyreFlate.SetBlendShapeWeight(strekk, 100f * ut * (1f - h));
    }

    Vector3 Felles(float side, float pust)
    {
        float s = Mathf.Sin(gatt) * side;
        return new Vector3(-treghet.x, pust + treghet.y + Mathf.Abs(Mathf.Cos(gatt)) * -sving * 0.6f * fart - 0.10f * inntrukket,
                           s * sving * 2.2f * fart - 0.20f * inntrukket);
    }
}
