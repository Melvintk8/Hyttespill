using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Bygger innloggingsvinduet, legger på vinmenyen og kobler dem til Vinkjeller og Spiller. Lyset påvirkes ikke.</summary>
public static class ByggInnlogging
{
    static readonly Color Vinrod = new Color(0.42f, 0.09f, 0.13f), Mork = new Color(0.10f, 0.06f, 0.05f),
        Felt = new Color(0.20f, 0.13f, 0.11f), Lys = new Color(1f, 0.96f, 0.88f), Dempet = new Color(0.80f, 0.72f, 0.62f);

    [MenuItem("Hytte/Legg innlogging og vinmeny i scenen")]
    public static void IScenen()
    {
        Bygg();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
    }

    public static void Bygg()
    {
        GameObject lerret = GameObject.Find("Skjerm"), spiller = GameObject.Find("Spiller");
        Transform gammel = lerret.transform.Find("Innlogging");
        if (gammel != null) Object.DestroyImmediate(gammel.gameObject);
        if (lerret.TryGetComponent(out Innloggingsvindu v)) Object.DestroyImmediate(v);
        if (!lerret.TryGetComponent(out GraphicRaycaster _)) lerret.AddComponent<GraphicRaycaster>();
        lerret.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

        Image rute = Flate("Innlogging", lerret.transform, new Color(0.03f, 0.02f, 0.02f, 0.72f));
        Fyll(rute.rectTransform);
        Image kort = Flate("Kort", rute.transform, new Color(Mork.r, Mork.g, Mork.b, 0.98f));
        kort.rectTransform.sizeDelta = new Vector2(640f, 0f);
        Stabel(kort.gameObject, 22f, new RectOffset(56, 56, 48, 48));
        kort.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Skrift("Tittel", kort.transform, "Vinsamlingen", 46, Lys, 60f);
        GameObject inn = Del("Innloggingsdel", kort.transform);
        InputField epost = Skrivefelt("Epost", inn.transform, "E-post", InputField.ContentType.EmailAddress);
        InputField passord = Skrivefelt("Passord", inn.transform, "Passord", InputField.ContentType.Password);
        Button loggInn = Knapp("Logg inn", inn.transform, Vinrod, Lys, 72f);
        Button glemt = Knapp("Glemt passord", inn.transform, Color.clear, Dempet, 48f);
        Button prove = Knapp("Se deg rundt med prøveviner", inn.transform, Color.clear, Dempet, 48f);
        GameObject navnedel = Del("Navnedel", kort.transform);
        InputField navn = Skrivefelt("Navn", navnedel.transform, "Hva heter du?", InputField.ContentType.Name);
        Button lagreNavn = Knapp("Fortsett", navnedel.transform, Vinrod, Lys, 72f);
        navnedel.SetActive(false);
        Text melding = Skrift("Melding", kort.transform, "", 24, Dempet, 64f);
        rute.gameObject.SetActive(false);

        var so = new SerializedObject(lerret.AddComponent<Innloggingsvindu>());
        void Koble(string felt, Object verdi) => so.FindProperty(felt).objectReferenceValue = verdi;
        Koble("kjeller", Object.FindAnyObjectByType<Vinkjeller>());
        Koble("spiller", spiller.GetComponent<Forsteperson>());
        Koble("hand", spiller.GetComponent<Hand>());
        Koble("rute", rute.gameObject);
        Koble("innloggingsdel", inn);
        Koble("navnedel", navnedel);
        Koble("epost", epost);
        Koble("passord", passord);
        Koble("navn", navn);
        Koble("loggInn", loggInn);
        Koble("glemt", glemt);
        Koble("prove", prove);
        Koble("lagreNavn", lagreNavn);
        Koble("melding", melding);
        so.ApplyModifiedPropertiesWithoutUndo();

        if (!lerret.TryGetComponent(out Vinmeny meny)) meny = lerret.AddComponent<Vinmeny>();
        so = new SerializedObject(meny);
        Koble("kjeller", Object.FindAnyObjectByType<Vinkjeller>());
        Koble("spiller", spiller.GetComponent<Forsteperson>());
        Koble("hand", spiller.GetComponent<Hand>());
        so.ApplyModifiedPropertiesWithoutUndo();

        lerret.transform.Find("Hintplate").gameObject.SetActive(false);
        // Vinduet slår dem på når samlingen er klar
        spiller.GetComponent<Forsteperson>().enabled = false;
        spiller.GetComponent<Hand>().enabled = false;
    }

    static Image Flate(string navn, Transform forelder, Color farge)
    {
        var b = new GameObject(navn).AddComponent<Image>();
        b.transform.SetParent(forelder, false);
        b.color = farge;
        return b;
    }

    static void Fyll(RectTransform r, float side = 0f)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(side, 0f);
        r.offsetMax = new Vector2(-side, 0f);
    }

    static void Stabel(GameObject g, float mellomrom, RectOffset luft)
    {
        var s = g.AddComponent<VerticalLayoutGroup>();
        s.spacing = mellomrom;
        s.padding = luft;
        s.childControlWidth = s.childControlHeight = s.childForceExpandWidth = true;
        s.childForceExpandHeight = false;
    }

    static GameObject Del(string navn, Transform forelder)
    {
        var g = new GameObject(navn, typeof(RectTransform));
        g.transform.SetParent(forelder, false);
        Stabel(g, 18f, new RectOffset());
        return g;
    }

    static void Hoyde(Component c, float h) => c.gameObject.AddComponent<LayoutElement>().preferredHeight = h;

    static Text Skrift(string navn, Transform forelder, string tekst, int storrelse, Color farge, float hoyde)
    {
        var t = new GameObject(navn).AddComponent<Text>();
        t.transform.SetParent(forelder, false);
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = storrelse;
        t.color = farge;
        t.alignment = TextAnchor.MiddleCenter;
        t.text = tekst;
        t.raycastTarget = false;
        if (hoyde > 0f) Hoyde(t, hoyde);
        return t;
    }

    static InputField Skrivefelt(string navn, Transform forelder, string hint, InputField.ContentType type)
    {
        Image b = Flate(navn, forelder, Felt);
        Hoyde(b, 72f);
        Text tomt = Skrift("Hint", b.transform, hint, 28, new Color(Dempet.r, Dempet.g, Dempet.b, 0.7f), 0f);
        Text tekst = Skrift("Tekst", b.transform, "", 28, Lys, 0f);
        foreach (Text t in new[] { tomt, tekst })
        {
            t.alignment = TextAnchor.MiddleLeft;
            Fyll(t.rectTransform, 24f);
        }
        tekst.supportRichText = false;
        var f = b.gameObject.AddComponent<InputField>();
        f.textComponent = tekst;
        f.placeholder = tomt;
        f.contentType = type;
        f.customCaretColor = true;
        f.caretColor = Lys;
        f.selectionColor = new Color(0.65f, 0.25f, 0.28f, 0.7f);
        return f;
    }

    static Button Knapp(string tekst, Transform forelder, Color bunn, Color farge, float hoyde)
    {
        Image b = Flate(tekst, forelder, bunn);
        Hoyde(b, hoyde);
        Fyll(Skrift("Tekst", b.transform, tekst, bunn.a > 0f ? 30 : 24, farge, 0f).rectTransform);
        return b.gameObject.AddComponent<Button>();
    }
}
