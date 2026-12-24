using System.Collections.Generic;
using System.Linq;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Velg en matrett, og se hvilke av vinene på hytta som passer.</summary>
public class Vinmat : Vinmeny.Side
{
    static readonly Matrett[] Retter = (Matrett[])System.Enum.GetValues(typeof(Matrett));

    readonly Vinmeny meny;
    readonly Dictionary<Matrett, Image> knapper = new Dictionary<Matrett, Image>();
    readonly RectTransform liste;
    readonly Text mangler;
    Matrett? valgt;

    public Vinmat(Vinmeny meny, Matrett? valgt = null)
    {
        this.meny = meny;
        this.valgt = valgt;
        RectTransform side = Ui.Kolonne(meny.NySide("Mat"), 20f);
        Rot = side.gameObject;
        RectTransform topp = Ui.Rad(Ui.Ny("Topp", side), 24f);
        Ui.Knapp(topp, "Tilbake", meny.Tilbake);
        Ui.Skrift(topp, "Hva skal dere spise?", Ui.Stor, Ui.Lys, TextAnchor.MiddleLeft, true);

        RectTransform rad = Ui.Rad(Ui.Ny("Retter", side), 14f);
        foreach (Matrett r in Retter)
            knapper[r] = Ui.Knapp(rad, Vinkunnskap.Navn(r), () => { this.valgt = r; Oppdater(); }).GetComponent<Image>();

        liste = Ui.Rull(side, 12f, out ScrollRect rull);
        Ui.Mal(rull, -1f, -1f, 1f, 1f);
        mangler = Ui.Skrift(side, "", Ui.Liten, Ui.Dempet);
    }

    public override void Oppdater()
    {
        foreach (var k in knapper) k.Value.color = k.Key == valgt ? Ui.Vinrod : Ui.Feltfarge;
        Ui.Tom(liste);
        int uten = meny.Samling.Finn(new Vinfilter()).Count(v => v.type == Vintype.Ukjent);
        mangler.text = uten == 0 ? "" : $"{uten} {(uten == 1 ? "vin mangler" : "viner mangler")} type og er ikke vurdert. Velg typen under Rediger på vinen.";
        mangler.gameObject.SetActive(uten > 0);
        if (valgt == null)
        {
            Beskjed("Velg en matrett, så foreslår vi viner fra samlingen deres.");
            return;
        }
        List<Matforslag> forslag = Vinkunnskap.TilRett(meny.Samling, valgt.Value);
        if (forslag.Count == 0) Beskjed($"Ingen av vinene på hytta passer spesielt godt til {Vinkunnskap.Navn(valgt.Value).ToLowerInvariant()}.");
        foreach (Matforslag f in forslag) NyRad(f);
    }

    void Beskjed(string tekst) => Ui.Mal(Ui.Skrift(liste, tekst, Ui.Vanlig, Ui.Dempet, TextAnchor.MiddleCenter), -1f, 200f);

    void NyRad(Matforslag f)
    {
        Matrett rett = valgt.Value;
        Image b = Ui.Mal(Ui.Boks("Forslag", liste, Ui.Kort), -1f, 164f);
        Ui.Rad(b, 24f, 16, 12);
        Ui.Trykkbar(b, () => meny.Bytt(new Vindetaljer(meny, f.vin.id) { Forrige = () => new Vinmat(meny, rett) }));
        new Ui.Flaskebilde(b.transform, 92f, 140f).Vis(f.vin, meny.Bilder);

        RectTransform midt = Ui.Kolonne(Ui.Mal(Ui.Ny("Tekst", b.transform), 0f, -1f, 4f), 4f, 0, 0, TextAnchor.MiddleLeft);
        Text navn = Ui.Mal(Ui.Skrift(midt, Vinmeny.Navn(f.vin), 32, Ui.Lys, TextAnchor.MiddleLeft, true), -1f, 42f);
        navn.resizeTextForBestFit = true;
        navn.resizeTextMinSize = 20;
        navn.resizeTextMaxSize = 32;
        navn.verticalOverflow = VerticalWrapMode.Truncate;
        Ui.Skrift(midt, f.match.hvorfor, Ui.Liten, Ui.Lys);
        Ui.Skrift(midt, $"{f.stil.navn}, serveres {f.stil.temperatur}", Ui.Liten, Ui.Dempet);

        RectTransform hoyre = Ui.Kolonne(Ui.Mal(Ui.Ny("Plass", b.transform), 0f, -1f, 2f), 6f, 0, 0, TextAnchor.MiddleLeft);
        Ui.Skrift(hoyre, f.match.poeng == 3 ? "Passer svært godt" : "Passer godt", Ui.Vanlig, f.match.poeng == 3 ? Ui.Gull : Ui.Lys);
        Ui.Skrift(hoyre, Vinoversikt.Plasser(meny.Samling.FlaskerAv(f.vin.id)), Ui.Liten, Ui.Dempet);
        Ui.Mal(Ui.Skrift(b.transform, meny.Samling.AntallPaHytta(f.vin.id).ToString(), 44, Ui.Gull, TextAnchor.MiddleCenter, true), 90f);
    }
}
