using System.Linq;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Kortet som viser mat, servering og lagring for vinen i hånden, uten at menyen åpnes.
/// Hand lager det når det trengs, og bestemmer når det vises.
/// </summary>
public class Infokort
{
    const float Bredde = 760f, Merkebredde = 190f;

    readonly RectTransform kort;

    public Infokort(Transform skjerm)
    {
        Image b = Ui.Boks("Infokort", skjerm, new Color(Ui.Bakgrunn.r, Ui.Bakgrunn.g, Ui.Bakgrunn.b, 0.94f));
        b.raycastTarget = false;
        kort = Ui.Kolonne(b, 12f, 36, 28);
        kort.anchorMin = kort.anchorMax = kort.pivot = new Vector2(0f, 1f);
        kort.anchoredPosition = new Vector2(32f, -32f);
        kort.sizeDelta = new Vector2(Bredde, 0f);
        kort.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        // Menyen og innloggingen skal ligge over. Styrespaken og teksten på skjermen ligger under på en telefon.
        Transform plate = Beroring.Aktiv ? skjerm.Find("Hintplate") : null;
        kort.SetSiblingIndex(plate == null ? 0 : plate.GetSiblingIndex() + 1);
        Skjul();
    }

    public bool Synlig => kort.gameObject.activeSelf;

    public void Skjul() => kort.gameObject.SetActive(false);

    public void Vis(Vin v, Flaske f, int antall)
    {
        Ui.Tom(kort);
        Ui.Skrift(kort, Vinmeny.Navn(v), Ui.Stor, Ui.Lys, TextAnchor.MiddleLeft, true);
        Vinopplysning o = Vinopplysninger.Finn(v);
        string under = Vinmeny.Slatt(v.produsent, v.region != "" || o == null ? v.region : o.omrade, v.land, v.druer.Count > 0 || o == null ? string.Join(", ", v.druer) : o.druer);
        if (under != "") Ui.Skrift(kort, under, Ui.Liten, Ui.Dempet);

        if (o != null)
        {
            foreach (var r in Vindetaljer.Opplysninger(v, o))
                Linje(r.navn, r.verdi, r.navn == "Passer til" ? Ui.Gull : (Color?)null);
            string forbehold = Vinopplysninger.Forbehold(v, o);
            Ui.Skrift(kort, $"{forbehold} Kilde: {string.Join(", ", o.Kilder.Select(k => k.navn))}.".Trim(), 20, Ui.Dempet);
        }
        Vinstil s = Vinkunnskap.Stil(v);
        if (s == null) Ui.Skrift(kort, "Velg vintype for denne vinen i menyen, så får du råd om mat og servering her.", Ui.Vanlig, Ui.Lys);
        else
        {
            var generelt = Vindetaljer.Generelt(v, o, s);
            if (generelt.Count > 0) Ui.Skrift(kort, o == null ? "Generelle råd for vinstilen" : "Ikke funnet for denne vinen, men vanlig for stilen", Ui.Liten, Ui.Dempet);
            foreach (var r in generelt) Linje(r.navn, r.verdi, r.navn == "Passer til" ? Ui.Gull : (Color?)null);
        }
        // Det familien har skrevet selv
        if (v.notater != "") Linje("Om vinen", v.notater);
        if (f.notater != "") Linje("Om flasken", f.notater);
        Linje("På hytta", antall == 1 ? "Dette er den siste flasken" : $"{antall} flasker");
        kort.gameObject.SetActive(true);
        // Kortet krympes så det alltid får plass
        LayoutRebuilder.ForceRebuildLayoutImmediate(kort);
        kort.localScale = Vector3.one * Mathf.Min(1f, (((RectTransform)kort.parent).rect.height - (Beroring.Aktiv ? 32f : 64f)) / kort.rect.height);
        if (Beroring.Aktiv) kort.anchoredPosition = new Vector2(16f, -16f);
    }

    void Linje(string navn, string verdi, Color? farge = null) => Vindetaljer.Opplysning(kort, navn, verdi, Merkebredde, Ui.Liten + 2, farge);
}
