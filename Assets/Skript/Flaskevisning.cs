using Hytte.Kjeller;
using UnityEngine;

/// <summary>Utseendet til en flaske. Ligger på flaskeprefaben, og fargen på kapselen viser vintypen.</summary>
public class Flaskevisning : MonoBehaviour
{
    /// <summary>Lengden på flasken fra bunn til topp, i meter.</summary>
    public const float Lengde = 0.30f;
    const float Radius = 0.0375f;
    const float BredSkala = 1.18f;

    [SerializeField] MeshRenderer flate;
    [Tooltip("Nummeret på kapselen i materiallisten til flasken.")]
    [SerializeField] int kapselNr = 1;
    [SerializeField] Material rod;
    [SerializeField] Material hvit;
    [SerializeField] Material rosa;
    [SerializeField] Material gull;
    [SerializeField] Material sort;
    [Tooltip("Gjennomsiktig materiale som viser hvor flasken havner.")]
    [SerializeField] Material forslag;

    public void VisType(Vintype type)
    {
        Material[] m = flate.sharedMaterials;
        m[kapselNr] = type == Vintype.Rodvin ? rod
            : type == Vintype.Hvitvin ? hvit
            : type == Vintype.Rose ? rosa
            : type == Vintype.Musserende ? gull
            : sort;
        flate.sharedMaterials = m;
    }

    public void VisSomForslag()
    {
        Material[] m = flate.sharedMaterials;
        for (int i = 0; i < m.Length; i++) m[i] = forslag;
        flate.sharedMaterials = m;
        flate.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>Legger flasken på en plass. Brede flasker ligger midt mellom sine to plasser.</summary>
    public void LeggPa(Transform plass, Transform ekstraPlass)
    {
        transform.SetPositionAndRotation(plass.position, plass.rotation);
        transform.localScale = Vector3.one;
        if (ekstraPlass == null) return;
        transform.position = (plass.position + ekstraPlass.position) / 2f + Vector3.up * (Radius * (BredSkala - 1f));
        transform.localScale = new Vector3(BredSkala, BredSkala, 1f);
    }
}
