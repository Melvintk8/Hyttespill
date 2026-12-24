using System;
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
        string under = Vinmeny.Slatt(v.produsent, v.region, v.land, string.Join(", ", v.druer));
        if (under != "") Ui.Skrift(kort, under, Ui.Liten, Ui.Dempet);

        Vinstil s = Vinkunnskap.Stil(v);
        if (s == null) Ui.Skrift(kort, "Velg vintype for denne vinen i menyen, så får du råd om mat og servering her.", Ui.Vanlig, Ui.Lys);
        else
        {
            Linje("Passer til", Vindetaljer.PasserTil(s), Ui.Gull);
            Linje("Til hverdags", s.hverdag);
            Linje("Spesiell middag", s.spesielt);
            Linje("Serveres", s.temperatur);
            Linje("Tips", s.servering);
            Linje("Smak", s.smak);
            Linje("Lagring", Vinkunnskap.Lagring(v, s, DateTime.Now.Year));
        }
        // Det familien har skrevet selv
        if (v.notater != "") Linje("Om vinen", v.notater);
        if (f.notater != "") Linje("Om flasken", f.notater);
        Linje("På hytta", antall == 1 ? "Dette er den siste flasken" : $"{antall} flasker");
        if (s != null) Ui.Skrift(kort, "Rådene gjelder vinstilen, ikke akkurat denne flasken.", 20, Ui.Dempet);
        kort.gameObject.SetActive(true);
        if (!Beroring.Aktiv) return;
        // På en liten skjerm krympes kortet så det alltid får plass
        LayoutRebuilder.ForceRebuildLayoutImmediate(kort);
        kort.localScale = Vector3.one * Mathf.Min(1f, (((RectTransform)kort.parent).rect.height - 32f) / kort.rect.height);
        kort.anchoredPosition = new Vector2(16f, -16f);
    }

    void Linje(string navn, string verdi, Color? farge = null) => Vindetaljer.Opplysning(kort, navn, verdi, Merkebredde, Ui.Liten + 2, farge);
}
