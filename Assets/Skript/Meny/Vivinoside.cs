using System.Collections.Generic;
using System.Linq;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Viser hva listen fra Vivino vil legge til, før noe lagres.</summary>
public class Vivinoside : Vinmeny.Side
{
    readonly Vinmeny meny;
    readonly List<Vivinovin> liste;
    readonly RectTransform innhold;
    readonly Text oppsummering;
    readonly Button knapp;

    public Vivinoside(Vinmeny meny, List<Vivinovin> liste)
    {
        this.meny = meny;
        this.liste = liste;
        RectTransform side = Ui.Kolonne(meny.NySide("Vivino"), 16f);
        Rot = side.gameObject;
        RectTransform topp = Ui.Rad(Ui.Ny("Topp", side), 24f);
        Ui.Knapp(topp, "Tilbake", meny.Tilbake);
        Ui.Skrift(topp, "Liste fra Vivino", Ui.Stor, Ui.Lys, TextAnchor.MiddleLeft, true).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        knapp = Ui.Knapp(topp, "Legg inn", LeggInn, Ui.Vinrod);
        oppsummering = Ui.Skrift(side, "", Ui.Vanlig, Ui.Dempet, TextAnchor.UpperLeft);
        innhold = Ui.Rull(side, 12f, out ScrollRect rull);
        Ui.Mal(rull, -1f, -1f, 1f, 1f);
    }

    void LeggInn()
    {
        int nye = Vivinoimport.Plan(meny.Samling, liste).Sum(l => l.Nye);
        meny.Kjor(() => Vivinoimport.LeggInnAsync(meny.Samling, liste, n => meny.Meld($"Lagrer {n} av {nye} flasker …", 30f)),
            $"{nye} flasker er lagt inn.", _ => meny.GaTilbake());
    }

    public override void Oppdater()
    {
        List<Importlinje> plan = Vivinoimport.Plan(meny.Samling, liste);
        int nye = plan.Sum(l => l.Nye);
        int uten = plan.GroupBy(l => Plassregister.SkapFor((l.finnes ?? l.fra.vin).type))
            .Sum(g => Mathf.Max(0, g.Sum(l => l.Nye) - Plassregister.Alle.Count(p => p.Skap == g.Key && meny.Samling.FlaskePa(p.Id) == null)));
        var med = new HashSet<string>(plan.Where(l => l.finnes != null).Select(l => l.finnes.id));
        List<Vin> andre = meny.Samling.Viner.Where(v => !med.Contains(v.id) && meny.Samling.AntallPaHytta(v.id) > 0).ToList();

        string tekst = nye == 0 ? "Alle flaskene i listen er allerede registrert." : $"{nye} flasker blir lagt til. Rødvin får plass i rødvinsskapet og resten i hvitvinsskapet. De kan flyttes senere.";
        if (uten > 0) tekst += $" Det er ikke plass til alle, så {uten} flasker blir stående uten fast plass.";
        if (andre.Count > 0) tekst += $" Dere har også {andre.Count} {(andre.Count == 1 ? "vin" : "viner")} som ikke står i listen. De står nederst, og blir ikke endret.";
        oppsummering.text = tekst;
        knapp.gameObject.SetActive(nye > 0);

        Ui.Tom(innhold);
        foreach (Importlinje l in plan)
            Linje(l.fra.vin, l.Nye == 0 ? "Er registrert" : l.harFraFor == 0 ? $"{l.Nye} nye" : $"{l.Nye} nye, har {l.harFraFor}", l.Nye == 0);
        foreach (Vin v in andre) Linje(v, "Ikke i listen", true);
    }

    void Linje(Vin v, string antall, bool dempet)
    {
        RectTransform rad = Ui.Rad(Ui.Ny("Vin", innhold), 20f, 0, 2, TextAnchor.UpperLeft);
        Ui.Mal(Ui.Skrift(rad, antall, Ui.Liten, dempet ? Ui.Dempet : Ui.Gull, TextAnchor.UpperLeft), 210f);
        Ui.Mal(Ui.Skrift(rad, Tekster.Navn(v.type), Ui.Liten, Ui.Dempet, TextAnchor.UpperLeft), 150f);
        Ui.Skrift(rad, Vinmeny.Slatt(v.produsent, Vinmeny.Navn(v), v.land), Ui.Liten, dempet ? Ui.Dempet : Ui.Lys, TextAnchor.UpperLeft)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }
}
