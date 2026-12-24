using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Listen over vinene, med søk, filtre og sortering.</summary>
public class Vinoversikt : Vinmeny.Side
{
    readonly Vinmeny meny;
    readonly Vinfilter filter = new Vinfilter();
    readonly InputField sok;
    readonly Text type, land, region, drue, argang, sortering, vis, tomt;
    readonly RectTransform liste;
    readonly List<Rad> rader = new List<Rad>();

    class Rad
    {
        public GameObject rot;
        public Ui.Flaskebilde bilde;
        public Image farge;
        public Text navn, opphav, druer, plass, antall;
        public string vinId;
    }

    public Vinoversikt(Vinmeny meny)
    {
        this.meny = meny;
        RectTransform side = meny.NySide("Oversikt");
        Rot = side.gameObject;
        Ui.Rad(side, 32f, 0, 0, TextAnchor.UpperLeft).GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;

        Image filtre = Ui.Mal(Ui.Boks("Filtre", side, Ui.Flate), Beroring.Aktiv ? 330f : 400f);
        Transform felt = filtre.transform;
        if (Beroring.Aktiv)
        {
            felt = Ui.Rull(filtre.transform, 10f, out ScrollRect filterrull, 14);
            Ui.Fyll(filterrull);
        }
        else Ui.Kolonne(filtre, 10f, 24, 20);
        sok = Ui.Skrivefelt(felt, "Søk i samlingen");
        sok.onValueChanged.AddListener(t => { filter.tekst = t; Oppdater(); });
        type = Valg(felt, "Type", VelgType);
        land = Valg(felt, "Land", () => VelgBlant("Land", v => v.land, filter.land, s => filter.land = s));
        region = Valg(felt, "Region", () => VelgBlant("Region", v => v.region, filter.region, s => filter.region = s));
        drue = Valg(felt, "Drue", VelgDrue);
        argang = Valg(felt, "Årgang", () => VelgBlant("Årgang", v => v.argang == 0 ? "" : v.argang.ToString(), Argang, s => filter.argang = s == "" ? 0 : int.Parse(s)));
        sortering = Valg(felt, "Sorter etter", VelgSortering);
        vis = Valg(felt, "Vis", () => { filter.barePaHytta = !filter.barePaHytta; Oppdater(); });
        Ui.Knapp(felt, "Nullstill", Nullstill, Ui.Usynlig, -1f, 52f, Ui.Liten);

        RectTransform hoyre = Ui.Mal(Ui.Ny("Liste", side), -1f, -1f, 1f);
        liste = Ui.Rull(hoyre, 12f, out ScrollRect rull);
        Ui.Fyll(rull);
        tomt = Ui.Skrift(hoyre, "", Ui.Vanlig, Ui.Dempet, TextAnchor.MiddleCenter);
        Ui.Fyll(tomt, 80f, 0f, 80f);
    }

    string Argang => filter.argang == 0 ? "" : filter.argang.ToString();

    static Text Valg(Transform f, string navn, Action trykk)
    {
        Image b = Ui.Mal(Ui.Boks(navn, f, Ui.Feltfarge), -1f, 76f);
        Ui.Kolonne(b, 0f, 20, 8);
        Ui.Mal(Ui.Skrift(b.transform, navn, 20, Ui.Dempet), -1f, 26f);
        Text verdi = Ui.Mal(Ui.Skrift(b.transform, "", Ui.Vanlig, Ui.Lys), -1f, 34f);
        Ui.Trykkbar(b, trykk);
        return verdi;
    }

    void VelgType()
    {
        IEnumerable<Vintype> finnes = meny.Samling.Viner.Select(v => v.type).Distinct().OrderBy(t => t == Vintype.Ukjent).ThenBy(t => t);
        var valg = new List<(string, Action)> { ("Alle", () => { filter.type = null; Oppdater(); }) };
        foreach (Vintype t in finnes) valg.Add((Tekster.Navn(t), () => { filter.type = t; Oppdater(); }));
        meny.Velg("Type", "", valg.ToArray());
    }

    void VelgBlant(string tittel, Func<Vin, string> hent, string naverdi, Action<string> sett)
    {
        var valg = new List<(string, Action)> { ("Alle", () => { sett(""); Oppdater(); }) };
        foreach (string s in Verdier(meny.Samling, hent)) valg.Add((s, () => { sett(s); Oppdater(); }));
        meny.Velg(tittel, valg.Count == 1 ? "Ingen av vinene har dette fylt ut ennå." : "", valg.ToArray());
    }

    void VelgDrue()
    {
        var valg = new List<(string, Action)> { ("Alle", () => { filter.drue = ""; Oppdater(); }) };
        foreach (string d in Ulike(meny.Samling.Viner.SelectMany(v => v.druer))) valg.Add((d, () => { filter.drue = d; Oppdater(); }));
        meny.Velg("Drue", valg.Count == 1 ? "Ingen av vinene har dette fylt ut ennå." : "", valg.ToArray());
    }

    static IEnumerable<string> Verdier(Vinsamling samling, Func<Vin, string> hent) =>
        Ulike(samling.Viner.Select(hent));

    static IEnumerable<string> Ulike(IEnumerable<string> alle) =>
        alle.Where(s => s != "").GroupBy(Sok.Normaliser).Select(g => g.First())
            .OrderBy(s => s, StringComparer.Create(CultureInfo.GetCultureInfo("nb-NO"), true));

    void VelgSortering()
    {
        (string, Action) Etter(string navn, Sortering s, bool synkende = false) =>
            (navn, () => { filter.sortering = s; filter.synkende = synkende; Oppdater(); });
        meny.Velg("Sorter etter", "", Etter("Navn", Sortering.Navn), Etter("Type", Sortering.Type), Etter("Land", Sortering.Land), Etter("Region", Sortering.Region),
            Etter("Årgang, eldste først", Sortering.Argang), Etter("Årgang, nyeste først", Sortering.Argang, true), Etter("Produsent", Sortering.Produsent));
    }

    void Nullstill()
    {
        filter.type = null;
        filter.land = filter.region = filter.drue = filter.tekst = "";
        filter.argang = 0;
        filter.barePaHytta = true;
        filter.sortering = Sortering.Navn;
        filter.synkende = false;
        sok.SetTextWithoutNotify("");
        Oppdater();
    }

    public override void Oppdater()
    {
        type.text = filter.type == null ? "Alle" : Tekster.Navn(filter.type.Value);
        land.text = filter.land == "" ? "Alle" : filter.land;
        region.text = filter.region == "" ? "Alle" : filter.region;
        drue.text = filter.drue == "" ? "Alle" : filter.drue;
        argang.text = Argang == "" ? "Alle" : Argang;
        sortering.text = filter.sortering == Sortering.Argang ? (filter.synkende ? "Årgang, nyeste først" : "Årgang, eldste først") : filter.sortering.ToString();
        vis.text = filter.barePaHytta ? "Bare viner på hytta" : "Også viner som er tomme";

        List<Vin> treff = meny.Samling.Finn(filter);
        for (int i = 0; i < Mathf.Max(treff.Count, rader.Count); i++)
        {
            if (i >= rader.Count) rader.Add(NyRad());
            rader[i].rot.SetActive(i < treff.Count);
            if (i < treff.Count) Fyll(rader[i], treff[i]);
        }
        tomt.text = treff.Count > 0 ? "" : meny.Samling.Viner.Count == 0
            ? "Samlingen er tom. Trykk «Legg til vin» for å registrere den første."
            : "Ingen viner passer til søket. Trykk «Nullstill» for å se alle.";
    }

    Rad NyRad()
    {
        var r = new Rad();
        Image b = Ui.Mal(Ui.Boks("Vin", liste, Ui.Kort), -1f, 148f);
        r.rot = b.gameObject;
        Ui.Rad(b, 24f, 16, 12);
        Ui.Trykkbar(b, () => meny.Bytt(new Vindetaljer(meny, r.vinId)));
        r.bilde = new Ui.Flaskebilde(b.transform, 92f, 124f);
        r.farge = Ui.Mal(Ui.Boks("Type", b.transform, Color.white), 8f, 100f);

        RectTransform midt = Ui.Kolonne(Ui.Mal(Ui.Ny("Tekst", b.transform), 0f, -1f, 3f), 2f, 0, 0, TextAnchor.MiddleLeft);
        r.navn = Linje(midt, 32, Ui.Lys, true);
        r.navn.resizeTextForBestFit = true;         // lange navn blir mindre i stedet for å bli kuttet
        r.navn.resizeTextMinSize = 20;
        r.navn.resizeTextMaxSize = 32;
        r.opphav = Linje(midt, Ui.Liten, Ui.Dempet);
        r.druer = Linje(midt, Ui.Liten, Ui.Dempet);
        r.plass = Ui.Mal(Ui.Skrift(b.transform, "", Ui.Liten, Ui.Dempet), 0f, 110f, 2f);
        r.antall = Ui.Mal(Ui.Skrift(b.transform, "", 44, Ui.Gull, TextAnchor.MiddleCenter, true), 100f);
        return r;
    }

    static Text Linje(Transform f, int storrelse, Color farge, bool tittel = false)
    {
        Text t = Ui.Mal(Ui.Skrift(f, "", storrelse, farge, TextAnchor.MiddleLeft, tittel), -1f, storrelse + 12f);
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    void Fyll(Rad r, Vin v)
    {
        r.vinId = v.id;
        r.bilde.Vis(v, meny.Bilder);
        r.farge.color = Ui.Vinfarge(v.type);
        r.navn.text = Vinmeny.Navn(v);
        r.opphav.text = Vinmeny.Slatt(v.produsent, v.region, v.land);
        r.druer.text = Vinmeny.Slatt(new[] { v.type == Vintype.Ukjent ? "" : Tekster.Navn(v.type) }.Concat(v.druer).ToArray());
        r.opphav.gameObject.SetActive(r.opphav.text != "");
        r.druer.gameObject.SetActive(r.druer.text != "");
        r.plass.text = Plasser(meny.Samling.FlaskerAv(v.id));
        r.antall.text = meny.Samling.AntallPaHytta(v.id).ToString();
    }

    /// <summary>Hyllene flaskene står på, for eksempel «Svart skap: hylle 1 og 4».</summary>
    public static string Plasser(List<Flaske> flasker)
    {
        if (flasker.Count == 0) return "Ingen på hytta";
        var linjer = flasker.Select(f => Plassregister.Finn(f.plass)).Where(p => p != null).GroupBy(p => p.Skap)
            .Select(g =>
            {
                List<string> h = g.Select(p => p.Hylle).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
                string hyller = h.Count == 1 ? h[0] : string.Join(", ", h.Take(h.Count - 1)) + " og " + h.Last();
                return (g.Key == "samsung" ? "Samsung-skapet: " : "Svart skap: ") + (h[0] == "bunn" ? "" : "hylle ") + hyller;
            }).ToList();
        int uten = flasker.Count(f => f.plass == "");
        if (uten > 0) linjer.Add($"{uten} uten fast plass");
        return string.Join("\n", linjer);
    }
}
