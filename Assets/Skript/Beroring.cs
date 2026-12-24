using System;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Knapper på skjermen for telefon og nettbrett: styrespak nede til venstre, dra ellers for å se rundt,
/// og knapper nede til høyre for det spilleren kan gjøre akkurat nå. Vinmeny legger den på Skjerm når den trengs.
/// </summary>
public class Beroring : MonoBehaviour
{
    const float Spakradius = 100f, Folsomhet = 0.16f;

    static bool? aktiv;
    /// <summary>Sann når spillet styres med fingrene. Da er også menyen tilpasset en liten skjerm.</summary>
    public static bool Aktiv => aktiv ??= Application.isMobilePlatform || Nettleser.ErBeroring();

    Forsteperson spiller;
    Hand hand;
    GameObject rot;
    RectTransform knott, knapper;
    Text boytekst;
    string vist = "";

    class Flate : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<PointerEventData> Dras, Slippes;
        int finger = int.MinValue;

        public void OnPointerDown(PointerEventData e)
        {
            if (finger != int.MinValue) return;
            finger = e.pointerId;
            e.useDragThreshold = false;
            Dras?.Invoke(e);
        }

        public void OnDrag(PointerEventData e) { if (e.pointerId == finger) Dras?.Invoke(e); }

        public void OnPointerUp(PointerEventData e) { if (e.pointerId == finger) Slipp(e); }

        void OnDisable() => Slipp(null);

        void Slipp(PointerEventData e)
        {
            finger = int.MinValue;
            Slippes?.Invoke(e);
        }
    }

    public void Koble(Forsteperson spiller, Hand hand)
    {
        this.spiller = spiller;
        this.hand = hand;

        // Skjermen er liten, så alt må være større enn på en PC
        var skala = GetComponent<CanvasScaler>();
        skala.referenceResolution = new Vector2(1280f, 600f);
        skala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Tilpass("Sikte", r => r.sizeDelta = new Vector2(9f, 9f));
        Tilpass("Hintplate", r =>
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, -20f);
        });
        Tilpass("Innlogging", r => { foreach (Transform t in r) t.localScale = Vector3.one * 0.9f; });

        RectTransform alt = Ui.Fyll(Ui.Ny("Beroring", transform));
        alt.SetSiblingIndex(0);             // menyen, kortet og innloggingen ligger over
        rot = alt.gameObject;

        Image se = Ui.Boks("Se rundt", alt, Ui.Usynlig, false);
        Ui.Fyll(se);
        se.gameObject.AddComponent<Flate>().Dras = e => spiller.BeroringSe += e.delta / skala.transform.localScale.x * Folsomhet;

        Image spak = Ui.Boks("Styrespak", alt, new Color(Ui.Bakgrunn.r, Ui.Bakgrunn.g, Ui.Bakgrunn.b, 0.45f), false);
        spak.sprite = Ui.Sirkel();
        Plasser(spak.rectTransform, Vector2.zero, new Vector2(40f, 40f), Vector2.one * (Spakradius * 2f));
        Image k = Ui.Boks("Knott", spak.transform, new Color(Ui.Lys.r, Ui.Lys.g, Ui.Lys.b, 0.7f), false);
        k.sprite = Ui.Sirkel();
        k.raycastTarget = false;
        knott = k.rectTransform;
        knott.sizeDelta = Vector2.one * 84f;
        var flate = spak.gameObject.AddComponent<Flate>();
        flate.Dras = e =>
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(spak.rectTransform, e.position, e.pressEventCamera, out Vector2 p);
            Vector2 v = Vector2.ClampMagnitude((p - spak.rectTransform.rect.center) / Spakradius, 1f);
            knott.anchoredPosition = v * (Spakradius * 0.6f);
            spiller.BeroringGa = v.magnitude < 0.15f ? Vector2.zero : v;
        };
        flate.Slippes = _ =>
        {
            knott.anchoredPosition = Vector2.zero;
            spiller.BeroringGa = Vector2.zero;
        };

        Button boy = Ui.Knapp(alt, "Bøy deg", () => spiller.BeroringBoy = !spiller.BeroringBoy, Gjennomsiktig(Ui.Bakgrunn), -1f, 68f);
        Plasser((RectTransform)boy.transform, Vector2.zero, new Vector2(270f, 40f), new Vector2(170f, 68f));
        boytekst = boy.GetComponentInChildren<Text>();

        knapper = Ui.Kolonne(Ui.Ny("Handlinger", alt), 12f, 0, 0, TextAnchor.LowerRight);
        Plasser(knapper, new Vector2(1f, 0f), new Vector2(-32f, 40f), new Vector2(330f, 0f));
        knapper.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    void LateUpdate()
    {
        bool vis = spiller.enabled && hand.enabled;
        if (rot.activeSelf != vis) rot.SetActive(vis);
        if (!vis) return;
        boytekst.text = spiller.BeroringBoy ? "Reis deg" : "Bøy deg";

        var s = new StringBuilder();
        foreach ((Hand.Handling h, string tekst) in hand.Valg) s.Append((int)h).Append(tekst).Append('\n');
        if (s.ToString() == vist) return;
        vist = s.ToString();
        Ui.Tom(knapper);
        // Det viktigste nederst, nærmest tommelen
        for (int i = hand.Valg.Count - 1; i >= 0; i--)
        {
            (Hand.Handling h, string tekst) = hand.Valg[i];
            Ui.Knapp(knapper, tekst, () => hand.Trykk(h), i == 0 ? Ui.Vinrod : Gjennomsiktig(Ui.Feltfarge), -1f, 68f);
        }
    }

    void Tilpass(string navn, Action<RectTransform> hva)
    {
        foreach (RectTransform r in GetComponentsInChildren<RectTransform>(true))
            if (r.name == navn) hva(r);
    }

    static Color Gjennomsiktig(Color c) => new Color(c.r, c.g, c.b, 0.85f);

    static void Plasser(RectTransform r, Vector2 hjorne, Vector2 plass, Vector2 storrelse)
    {
        r.anchorMin = r.anchorMax = r.pivot = hjorne;
        r.anchoredPosition = plass;
        r.sizeDelta = storrelse;
    }
}
