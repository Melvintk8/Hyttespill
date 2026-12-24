using System;
using System.Collections.Generic;
using System.Linq;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Begge skapene sett forfra, der man trykker på plassene flaskene skal stå på.</summary>
public class Plassvelger : Vinmeny.Side
{
    static float Rute => Beroring.Aktiv ? 47f : 54f;
    static float Navnebredde => Beroring.Aktiv ? 74f : 90f;
    static float Luft => Beroring.Aktiv ? 18f : 32f;

    readonly Vinmeny meny;
    readonly int maks;
    readonly Flaske flyttes;
    readonly Text status;
    readonly Text bredtekst;
    readonly List<string> valgt = new List<string>();
    readonly Dictionary<string, (Image flate, Button knapp)> ruter = new Dictionary<string, (Image, Button)>();
    bool bred;

    /// <param name="maks">Hvor mange flasker som skal plasseres.</param>
    /// <param name="flyttes">Flasken som flyttes, eller null for nye flasker. Bare den kan være bred.</param>
    /// <param name="ferdig">Får plassene i rekkefølge. For en bred flaske er det to.</param>
    public Plassvelger(Vinmeny meny, string tittel, int maks, IEnumerable<string> fraFor, Flaske flyttes, Action<List<string>, bool> ferdig)
    {
        this.meny = meny;
        this.maks = maks;
        this.flyttes = flyttes;
        valgt.AddRange(fraFor.Where(p => p != ""));
        bred = flyttes != null && flyttes.ekstraPlass != "";

        RectTransform side = Ui.Kolonne(meny.NySide("Plassvelger"), 20f);
        Rot = side.gameObject;
        RectTransform topp = Ui.Rad(Ui.Ny("Topp", side), 20f);
        Ui.Knapp(topp, "Tilbake", meny.Tilbake);
        Ui.Skrift(topp, tittel, Ui.Stor, Ui.Lys, TextAnchor.MiddleLeft, true).horizontalOverflow = HorizontalWrapMode.Overflow;
        status = Ui.Mal(Ui.Skrift(topp, "", Ui.Vanlig, Ui.Dempet, TextAnchor.MiddleRight), -1f, 64f, 1f);
        if (flyttes != null) bredtekst = Ui.Knapp(topp, "", ByttBredde).GetComponentInChildren<Text>();
        Ui.Knapp(topp, "Ingen fast plass", () => { valgt.Clear(); Oppdater(); });
        Ui.Knapp(topp, "Ferdig", () =>
        {
            if (bred && valgt.Count == 1) meny.Meld("En bred flaske trenger to plasser ved siden av hverandre.");
            else ferdig(valgt.ToList(), bred && valgt.Count == 2);
        }, Ui.Vinrod);

        Transform under = side;
        if (Beroring.Aktiv)
        {
            under = Ui.Rull(side, 16f, out ScrollRect rull);
            Ui.Mal(rull, -1f, -1f, 1f, 1f);
        }
        RectTransform skap = Ui.Rad(Ui.Ny("Skap", under), Beroring.Aktiv ? 16f : 40f, 0, 0, TextAnchor.UpperLeft);
        RectTransform svart = Skap(skap, "Svart skap");
        RectTransform rad = Ui.Rad(Ui.Ny("Overskrift", svart), Luft);
        Ui.Mal(Ui.Skrift(rad, "", Ui.Liten, Ui.Dempet), Navnebredde);
        foreach (string t in new[] { "Foran", "Bak" }) Ui.Mal(Ui.Skrift(rad, t, Ui.Liten, Ui.Dempet), 6 * Rute + 5 * 6f);
        for (int h = 1; h <= 7; h++)
            foreach (int lag in h == 7 ? new[] { 2, 1 } : new[] { 1 })
            {
                rad = Hylle(svart, lag == 2 ? "7, øverst" : h.ToString());
                foreach (string r in new[] { "foran", "bak" }) Gruppe(rad, p => p.Skap == "svart" && p.Hylle == h.ToString() && p.Rad == r && p.Lag == lag);
            }

        RectTransform samsung = Skap(skap, "Samsung-skapet");
        for (int h = 1; h <= 5; h++) Gruppe(Hylle(samsung, h.ToString()), p => p.Skap == "samsung" && p.Hylle == h.ToString());
        foreach (int lag in new[] { 2, 1 }) Gruppe(Hylle(samsung, lag == 2 ? "Bunn, øverst" : "Bunn"), p => p.Hylle == "bunn" && p.Lag == lag);

        RectTransform forklaring = Ui.Rad(Ui.Ny("Forklaring", under), 14f);
        foreach ((string t, Color f) in new[] { ("Ledig", Ui.Feltfarge), ("Valgt", Ui.Gull), ("Opptatt, i vinens farge", Ui.Vinfarge(Vintype.Rodvin)) })
        {
            Ui.Mal(Ui.Boks("Farge", forklaring, f), 28f, 28f);
            Ui.Skrift(forklaring, t + "      ", Ui.Liten, Ui.Dempet).horizontalOverflow = HorizontalWrapMode.Overflow;
        }
    }

    static RectTransform Skap(Transform f, string navn)
    {
        Image b = Ui.Mal(Ui.Boks(navn, f, Ui.Flate), -1f, -1f, 0f, 0f);
        RectTransform k = Ui.Kolonne(b, 8f, Beroring.Aktiv ? 16 : 28, 20);
        Ui.Mal(Ui.Skrift(k, navn, Ui.Vanlig, Ui.Gull), -1f, 38f);
        return k;
    }

    static RectTransform Hylle(Transform f, string navn)
    {
        RectTransform rad = Ui.Rad(Ui.Ny("Hylle " + navn, f), Luft);
        Ui.Mal(Ui.Skrift(rad, navn, navn.Length > 2 ? 18 : Ui.Liten, Ui.Dempet), Navnebredde, Rute);
        return rad;
    }

    void Gruppe(Transform f, Func<Plass, bool> hvilke)
    {
        RectTransform g = Ui.Rad(Ui.Ny("Plasser", f), 6f);
        foreach (Plass p in Plassregister.Alle.Where(hvilke))
        {
            Image b = Ui.Mal(Ui.Boks(p.Id, g, Ui.Feltfarge), Rute, Rute);
            Ui.Skrift(Ui.Fyll(Ui.Ny("Nr", b.transform)), p.Nr.ToString(), Ui.Liten, Ui.Lys, TextAnchor.MiddleCenter);
            Ui.Fyll(b.GetComponentInChildren<Text>());
            string id = p.Id;
            Button knapp = Ui.Trykkbar(b, () => Trykk(id));
            ColorBlock farger = knapp.colors;
            farger.disabledColor = farger.normalColor;      // opptatte plasser skal vises i vinens farge
            knapp.colors = farger;
            ruter[id] = (b, knapp);
        }
    }

    void ByttBredde()
    {
        bred = !bred;
        if (valgt.Count > 0)
        {
            string forste = valgt[0];
            valgt.Clear();
            Trykk(forste);
        }
        else Oppdater();
    }

    void Trykk(string id)
    {
        if (valgt.Contains(id) && !(bred && valgt.Count == 1))
        {
            if (bred) valgt.Clear();
            else valgt.Remove(id);
        }
        else if (bred)
        {
            string nabo = Plassregister.Naboer(id).Select(p => p.Id).FirstOrDefault(Ledig);
            if (nabo == null) meny.Meld("Ingen ledig plass ved siden av.");
            else
            {
                valgt.Clear();
                valgt.Add(id);
                valgt.Add(nabo);
            }
        }
        else
        {
            if (maks == 1) valgt.Clear();
            if (valgt.Count < maks) valgt.Add(id);
            else meny.Meld(maks == 1 ? "" : $"Alle {maks} flaskene har fått plass.");
        }
        Oppdater();
    }

    bool Ledig(string id)
    {
        Flaske f = meny.Samling.FlaskePa(id);
        return f == null || flyttes != null && f.id == flyttes.id;
    }

    public override void Oppdater()
    {
        // En plass i øvre lag kan bare brukes når laget under er fullt, medregnet det som er valgt nå
        bool Kan(string id) => Ledig(id) && Plassregister.LagetUnder(id).All(p => !Ledig(p.Id) || valgt.Contains(p.Id));
        while (valgt.RemoveAll(id => !Kan(id)) > 0) { }

        foreach (var r in ruter)
        {
            Flaske f = Ledig(r.Key) ? null : meny.Samling.FlaskePa(r.Key);
            bool erValgt = valgt.Contains(r.Key), kan = f == null && Kan(r.Key);
            r.Value.flate.color = f != null ? Ui.Vinfarge(meny.Samling.FinnVin(f.vinId).type) : erValgt ? Ui.Gull : kan ? Ui.Feltfarge : Ui.Flate;
            r.Value.knapp.interactable = kan;
            r.Value.flate.GetComponentInChildren<Text>().color = erValgt ? Ui.Bakgrunn : f != null ? Ui.Usynlig : kan ? Ui.Lys : new Color(Ui.Dempet.r, Ui.Dempet.g, Ui.Dempet.b, 0.35f);
        }
        if (bredtekst != null) bredtekst.text = bred ? "Bred flaske" : "Vanlig flaske";
        status.text = bred && valgt.Count == 2 ? "To plasser valgt" : maks > 1 ? $"{valgt.Count} av {maks} plassert"
            : valgt.Count == 0 ? "Ingen fast plass" : Plassregister.Finn(valgt[0]).Visningsnavn;
    }
}
