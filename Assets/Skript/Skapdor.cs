using UnityEngine;

/// <summary>
/// Åpner og lukker døra på et vinskap. Ligger på roten av vinskapet, så hele skapet kan pekes på.
/// </summary>
public class Skapdor : MonoBehaviour
{
    [Tooltip("Objektet som svinger. Origo må ligge i hengselen.")]
    [SerializeField] Transform hengsel;
    [Tooltip("Grader rundt loddrett akse når døra er helt åpen. Fortegnet bestemmer retningen.")]
    [SerializeField] float apenVinkel = 90f;
    [SerializeField] float sekunder = 0.9f;

    Quaternion lukket;
    float andel;

    public bool ErApen { get; private set; }
    public bool HeltApen => ErApen && Mathf.Approximately(andel, 1f);

    void Awake()
    {
        lukket = hengsel.localRotation;
    }

    public void Veksle()
    {
        ErApen = !ErApen;
    }

    void Update()
    {
        float mal = ErApen ? 1f : 0f;
        if (Mathf.Approximately(andel, mal)) return;

        andel = Mathf.MoveTowards(andel, mal, Time.deltaTime / sekunder);
        float vinkel = Mathf.SmoothStep(0f, 1f, andel) * apenVinkel;
        Vector3 opp = hengsel.parent.InverseTransformDirection(Vector3.up);
        hengsel.localRotation = Quaternion.AngleAxis(vinkel, opp) * lukket;
    }
}
