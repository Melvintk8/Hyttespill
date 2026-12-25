using System;
using System.Collections.Generic;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Farger, skrift og byggeklosser som menyen er laget av.</summary>
public static class Ui
{
    public static readonly Color Bakgrunn = Hex(0x140C0A), Flate = Hex(0x211512), Kort = Hex(0x2D1D18), Feltfarge = Hex(0x3A2720),
        Lys = Hex(0xFFF5E0), Dempet = Hex(0xC9B49C), Gull = Hex(0xD0A862), Vinrod = Hex(0x7A1C2A), Usynlig = new Color(0f, 0f, 0f, 0f);

    public const int Liten = 22, Vanlig = 26, Stor = 34, Tittel = 48;

    static Font brod, overskrift;
    static Sprite rund, sirkel, flaske;

    // Unitys innebygde skrift mangler tegn som – og ’ på en nettside, så der brukes en skrift som følger med spillet
    static Font Brod => brod != null ? brod : brod = Nettleser.Aktiv ? Resources.Load<Font>("Nettskrift") : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    // Georgia finnes på både Mac, Windows og iPhone, men en nettside får ikke bruke skriftene på maskinen
    static Font Overskrift => overskrift != null ? overskrift : overskrift = Nettleser.Aktiv ? Brod : Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman" }, Tittel);

    /// <summary>Tekstene som ligger ferdig i scenen, får også skriften med alle tegnene.</summary>
    public static void RettSkriftINettleser()
    {
        if (!Nettleser.Aktiv) return;
        foreach (Text t in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include)) t.font = Brod;
    }

    static Color Hex(int h) => new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255);

    public static Color Vinfarge(Vintype t)
    {
        switch (t)
        {
            case Vintype.Rodvin: return Hex(0x9C2338);
            case Vintype.Hvitvin: return Hex(0xD9CB85);
            case Vintype.Rose: return Hex(0xE59C9C);
            case Vintype.Musserende: return Hex(0xD8B23C);
            case Vintype.Dessertvin: return Hex(0xC07E2C);
            case Vintype.Sterkvin: return Hex(0x8A4B28);
            case Vintype.Oransjevin: return Hex(0xD87A30);
            default: return Hex(0x8B7C70);
        }
    }

    // --- Byggeklosser -------------------------------------------------------------------

    public static RectTransform Ny(string navn, Transform forelder)
    {
        var r = new GameObject(navn, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(forelder, false);
        return r;
    }

    public static Image Boks(string navn, Transform forelder, Color farge, bool avrundet = true)
    {
        var b = Ny(navn, forelder).gameObject.AddComponent<Image>();
        b.color = farge;
        if (avrundet)
        {
            b.sprite = Rund();
            b.type = Image.Type.Sliced;
        }
        return b;
    }

    public static RectTransform Fyll(Component c, float venstre = 0f, float bunn = 0f, float hoyre = 0f, float topp = 0f)
    {
        var r = (RectTransform)c.transform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(venstre, bunn);
        r.offsetMax = new Vector2(-hoyre, -topp);
        return r;
    }

    /// <summary>Negativ verdi betyr at størrelsen ikke bestemmes her. En fast størrelse strekkes ikke, med mindre fyll er satt.</summary>
    public static T Mal<T>(T c, float bredde = -1f, float hoyde = -1f, float fyllBredde = -1f, float fyllHoyde = -1f) where T : Component
    {
        if (!c.TryGetComponent(out LayoutElement l)) l = c.gameObject.AddComponent<LayoutElement>();
        l.minWidth = l.preferredWidth = bredde;
        l.minHeight = l.preferredHeight = hoyde;
        l.flexibleWidth = bredde >= 0f && fyllBredde < 0f ? 0f : fyllBredde;
        l.flexibleHeight = hoyde >= 0f && fyllHoyde < 0f ? 0f : fyllHoyde;
        return c;
    }

    static T Oppsett<T>(Component c, float mellomrom, int sider, int oppNed, TextAnchor hvor) where T : HorizontalOrVerticalLayoutGroup
    {
        var g = c.gameObject.AddComponent<T>();
        g.spacing = mellomrom;
        g.padding = new RectOffset(sider, sider, oppNed, oppNed);
        g.childAlignment = hvor;
        g.childControlWidth = g.childControlHeight = true;
        g.childForceExpandWidth = g.childForceExpandHeight = false;
        return g;
    }

    public static RectTransform Rad(Component c, float mellomrom = 16f, int sider = 0, int oppNed = 0, TextAnchor hvor = TextAnchor.MiddleLeft)
    {
        Oppsett<HorizontalLayoutGroup>(c, mellomrom, sider, oppNed, hvor);
        return (RectTransform)c.transform;
    }

    public static RectTransform Kolonne(Component c, float mellomrom = 16f, int sider = 0, int oppNed = 0, TextAnchor hvor = TextAnchor.UpperLeft)
    {
        Oppsett<VerticalLayoutGroup>(c, mellomrom, sider, oppNed, hvor).childForceExpandWidth = true;
        return (RectTransform)c.transform;
    }

    public static Text Skrift(Transform forelder, string tekst, int storrelse, Color farge, TextAnchor hvor = TextAnchor.MiddleLeft, bool tittel = false)
    {
        var t = Ny("Tekst", forelder).gameObject.AddComponent<Text>();
        t.font = tittel ? Overskrift : Brod;
        t.fontSize = storrelse;
        t.color = farge;
        t.alignment = hvor;
        t.text = tekst;
        t.supportRichText = false;
        t.raycastTarget = false;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    public static Button Knapp(Transform forelder, string tekst, Action trykk, Color? bunn = null, float bredde = -1f, float hoyde = 64f, int storrelse = Vanlig)
    {
        Color farge = bunn ?? Feltfarge;
        Image b = Boks("Knapp " + tekst, forelder, farge);
        Mal(b, bredde, hoyde);
        Rad(b, 0f, 28, 0, TextAnchor.MiddleCenter);
        Skrift(b.transform, tekst, storrelse, farge.a > 0f ? Lys : Dempet, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
        return Trykkbar(b, trykk);
    }

    /// <summary>Gjør en flate til en knapp som lysner når den pekes på.</summary>
    public static Button Trykkbar(Image b, Action trykk)
    {
        var k = b.gameObject.AddComponent<Button>();
        if (b.color.a == 0f) b.color = new Color(1f, 1f, 1f, 0.001f);
        ColorBlock f = k.colors;
        f.normalColor = f.selectedColor = new Color(0.86f, 0.86f, 0.86f);
        f.highlightedColor = Color.white;
        f.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        f.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.45f);
        f.fadeDuration = 0.1f;
        k.colors = f;
        k.navigation = new Navigation { mode = Navigation.Mode.None };
        k.onClick.AddListener(() => trykk());
        return k;
    }

    public static InputField Skrivefelt(Transform forelder, string hint, string verdi = "", InputField.ContentType type = InputField.ContentType.Standard, bool flereLinjer = false)
    {
        Image b = Boks("Felt " + hint, forelder, Feltfarge);
        Mal(b, -1f, flereLinjer ? 150f : 64f);
        Text tomt = Skrift(b.transform, hint, Vanlig, new Color(Dempet.r, Dempet.g, Dempet.b, 0.65f)), tekst = Skrift(b.transform, "", Vanlig, Lys);
        foreach (Text t in new[] { tomt, tekst })
        {
            t.alignment = flereLinjer ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            Fyll(t, 20f, flereLinjer ? 14f : 4f, 20f, flereLinjer ? 14f : 4f);
        }
        var f = b.gameObject.AddComponent<InputField>();
        f.textComponent = tekst;
        f.placeholder = tomt;
        f.contentType = type;
        if (flereLinjer) f.lineType = InputField.LineType.MultiLineNewline;
        f.customCaretColor = true;
        f.caretColor = Lys;
        f.selectionColor = new Color(0.65f, 0.25f, 0.28f, 0.7f);
        f.navigation = new Navigation { mode = Navigation.Mode.None };
        f.text = verdi;
        // Unity setter feltet tilbake til slik det var når noen trykker Esc. Her skal teksten bli stående.
        string skrevet = verdi;
        f.onValueChanged.AddListener(t => { if (!f.wasCanceled) skrevet = t; });
        f.onEndEdit.AddListener(_ => { if (f.wasCanceled) f.text = skrevet; });
        return f;
    }

    /// <summary>Rullbart område. Gir innholdet som ting legges i, ovenfra og ned.</summary>
    public static RectTransform Rull(Transform forelder, float mellomrom, out ScrollRect rull, int luft = 0)
    {
        rull = Ny("Rull", forelder).gameObject.AddComponent<ScrollRect>();
        Image vindu = Boks("Vindu", rull.transform, new Color(0f, 0f, 0f, 0f), false);
        Fyll(vindu, 0f, 0f, 20f);
        vindu.gameObject.AddComponent<RectMask2D>();
        RectTransform innhold = Kolonne(Ny("Innhold", vindu.transform), mellomrom, luft, luft);
        innhold.anchorMin = new Vector2(0f, 1f);
        innhold.anchorMax = Vector2.one;
        innhold.pivot = new Vector2(0.5f, 1f);
        innhold.sizeDelta = Vector2.zero;
        innhold.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Image spor = Boks("Rullefelt", rull.transform, new Color(1f, 1f, 1f, 0.05f));
        spor.rectTransform.anchorMin = new Vector2(1f, 0f);
        spor.rectTransform.anchorMax = Vector2.one;
        spor.rectTransform.pivot = new Vector2(1f, 0.5f);
        spor.rectTransform.sizeDelta = new Vector2(12f, 0f);
        Image handtak = Boks("Håndtak", spor.transform, new Color(Dempet.r, Dempet.g, Dempet.b, 0.6f));
        handtak.rectTransform.sizeDelta = Vector2.zero;
        var felt = spor.gameObject.AddComponent<Scrollbar>();
        felt.handleRect = handtak.rectTransform;
        felt.targetGraphic = handtak;
        felt.direction = Scrollbar.Direction.BottomToTop;

        rull.viewport = vindu.rectTransform;
        rull.content = innhold;
        rull.horizontal = false;
        rull.scrollSensitivity = 40f;
        rull.movementType = ScrollRect.MovementType.Clamped;
        rull.verticalScrollbar = felt;
        rull.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return innhold;
    }

    public static void Tom(Transform t)
    {
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            GameObject g = t.GetChild(i).gameObject;
            g.SetActive(false);                 // Destroy virker først etter bildet er tegnet
            g.transform.SetParent(null);
            UnityEngine.Object.Destroy(g);
        }
    }

    // --- Flaskebilde --------------------------------------------------------------------

    /// <summary>En ramme med bildet av vinen, eller en tegnet flaske i vintypens farge når den ikke har noe.</summary>
    public class Flaskebilde
    {
        readonly RawImage foto;
        readonly AspectRatioFitter passform;
        readonly Image tegnet;
        string viser = "";

        public Flaskebilde(Transform forelder, float bredde, float hoyde)
        {
            Image ramme = Mal(Boks("Bilde", forelder, Bakgrunn), bredde, hoyde);
            Ramme = ramme;
            ramme.gameObject.AddComponent<RectMask2D>();
            tegnet = Boks("Tegnet flaske", ramme.transform, Color.white, false);
            tegnet.sprite = Flaskeform();
            tegnet.preserveAspect = true;
            tegnet.raycastTarget = false;
            Fyll(tegnet, 0f, hoyde * 0.08f, 0f, hoyde * 0.08f);
            foto = Ny("Foto", ramme.transform).gameObject.AddComponent<RawImage>();
            foto.raycastTarget = false;
            Fyll(foto);
            passform = foto.gameObject.AddComponent<AspectRatioFitter>();
            passform.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        }

        public Image Ramme { get; }

        public async void Vis(Vin v, Bildearkiv arkiv)
        {
            tegnet.color = Vinfarge(v.type);
            if (viser == v.bilde && v.bilde != "" && foto.texture != null) return;
            viser = v.bilde;
            VisTekstur(null);
            Texture2D t = await arkiv.HentAsync(v.bilde);
            if (foto != null && viser == v.bilde) VisTekstur(t);
        }

        public void VisTekstur(Texture2D t)
        {
            foto.texture = t;
            foto.enabled = t != null;
            tegnet.enabled = t == null;
            if (t != null) passform.aspectRatio = (float)t.width / t.height;
        }
    }

    static Sprite Rund()
    {
        if (rund != null) return rund;
        const int n = 32;
        const float r = 10f;
        return rund = Tegn(n, n, (x, y) =>
        {
            float dx = Mathf.Max(r - x, x - (n - r), 0f), dy = Mathf.Max(r - y, y - (n - r), 0f);
            return Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
        }, new Vector4(r + 1f, r + 1f, r + 1f, r + 1f));
    }

    public static Sprite Sirkel()
    {
        const int n = 256;
        return sirkel != null ? sirkel : sirkel = Tegn(n, n, (x, y) => Mathf.Clamp01(n / 2f - Vector2.Distance(new Vector2(x, y), Vector2.one * (n / 2f))), Vector4.zero);
    }

    static Sprite Flaskeform()
    {
        if (flaske != null) return flaske;
        const int b = 80, h = 300;
        return flaske = Tegn(b, h, (x, y) =>
        {
            // Halv bredde nedenfra: kropp, skulder, hals og krage
            float halv = y < 190f ? 37f : y < 232f ? Mathf.Lerp(37f, 12f, Mathf.SmoothStep(0f, 1f, (y - 190f) / 42f)) : y < 284f ? 12f : 14.5f;
            if (y < 8f) halv -= (8f - y) * 0.6f;
            float dekning = Mathf.Clamp01(halv - Mathf.Abs(x - b / 2f) + 0.5f);
            bool etikett = y > 62f && y < 142f && Mathf.Abs(x - b / 2f) < 37f;
            return dekning * (etikett ? 0.55f : 1f);
        }, Vector4.zero);
    }

    static Sprite Tegn(int b, int h, Func<float, float, float> dekning, Vector4 kant)
    {
        var t = new Texture2D(b, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        var p = new Color32[b * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < b; x++) p[y * b + x] = new Color32(255, 255, 255, (byte)(255f * dekning(x + 0.5f, y + 0.5f)));
        t.SetPixels32(p);
        t.Apply();
        var s = Sprite.Create(t, new Rect(0, 0, b, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, kant);
        s.hideFlags = HideFlags.HideAndDontSave;
        return s;
    }
}
