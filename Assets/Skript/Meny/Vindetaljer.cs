using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Alt om én vin: opplysninger, hver flaske på hytta, flasker som er tatt ut, og historikk.</summary>
public class Vindetaljer : Vinmeny.Side
{
    readonly Vinmeny meny;
    readonly string vinId;
    readonly Ui.Flaskebilde bilde;
    readonly RectTransform innhold;

    public Vindetaljer(Vinmeny meny, string vinId)
    {
        this.meny = meny;
        this.vinId = vinId;
        RectTransform side = meny.NySide("Detaljer");
        Rot = side.gameObject;
        Ui.Rad(side, 40f, 0, 0, TextAnchor.UpperLeft).GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;

        RectTransform venstre = Ui.Kolonne(Ui.Mal(Ui.Ny("Venstre", side), Beroring.Aktiv ? 280f : 440f), 14f);
        Ui.Knapp(venstre, "Tilbake", meny.Tilbake);
        bilde = new Ui.Flaskebilde(venstre, -1f, Beroring.Aktiv ? 200f : 480f);
        Ui.Mal(bilde.Ramme, -1f, -1f, -1f, 1f);
        Ui.Knapp(venstre, "Rediger", () => meny.Bytt(new Vinskjema(meny, meny.Samling.FinnVin(vinId)) { Forrige = Igjen }));
        Ui.Knapp(venstre, "Legg til flasker", () => meny.Bytt(new Vinskjema(meny, meny.Samling.FinnVin(vinId), true) { Forrige = Igjen }), Ui.Vinrod);

        innhold = Ui.Rull(side, 14f, out ScrollRect rull);
        Ui.Mal(rull, -1f, -1f, 1f);
    }

    Vinmeny.Side Igjen() => new Vindetaljer(meny, vinId) { Forrige = Forrige };

    public override void Oppdater()
    {
        Vin v = meny.Samling.FinnVin(vinId);
        if (v == null)
        {
            meny.GaTilbake();
            return;
        }
        bilde.Vis(v, meny.Bilder);
        Ui.Tom(innhold);

        List<Flaske> flasker = meny.Samling.FlaskerAv(vinId);
        Ui.Skrift(innhold, Vinmeny.Navn(v), Ui.Tittel, Ui.Lys, TextAnchor.MiddleLeft, true);
        if (v.produsent != "") Ui.Skrift(innhold, v.produsent, Ui.Stor, Ui.Gull);
        Image kort = Ui.Boks("Opplysninger", innhold, Ui.Flate);
        Ui.Kolonne(kort, 10f, 28, 20);
        Opplysning(kort.transform, "Type", Tekster.Navn(v.type));
        Opplysning(kort.transform, "Årgang", v.argang == 0 ? "" : v.argang.ToString());
        Vinopplysning slatt = Vinopplysninger.Finn(v);         // fyller ut det familien ikke har skrevet selv
        Opplysning(kort.transform, "Land og region", Vinmeny.Slatt(v.region != "" || slatt == null ? v.region : slatt.omrade, v.land));
        Opplysning(kort.transform, "Druer", v.druer.Count > 0 || slatt == null ? string.Join(", ", v.druer) : slatt.druer);
        Opplysning(kort.transform, "På hytta", flasker.Count == 1 ? "1 flaske" : flasker.Count + " flasker");
        if (v.notater != "") Opplysning(kort.transform, "Notater", v.notater);

        VisKunnskap(v);
        if (flasker.Count > 0) Overskrift("Flaskene");
        foreach (Flaske f in flasker.OrderBy(f => f.plass == "").ThenBy(f => f.plass, StringComparer.Ordinal))
        {
            RectTransform rad = Flaskerad(Vinmeny.Sted(f), Vinmeny.Slatt(f.ekstraPlass == "" ? "" : "bred flaske", Kjop(f), f.notater));
            Ui.Knapp(rad, "Rediger flaske", () => meny.Bytt(new Flaskeskjema(meny, f) { Forrige = Igjen }));
            Ui.Knapp(rad, f.plass == "" ? "Velg plass" : "Flytt", () => Flytt(f));
            Ui.Knapp(rad, "Ta ut", () => TaUt(v, f));
        }

        List<Flaske> uttatte = meny.Samling.UttatteAv(vinId);
        if (uttatte.Count > 0) Overskrift("Tatt ut");
        List<Hendelse> historikk = meny.Samling.Historikk(vinId);
        foreach (Flaske f in uttatte)
        {
            Hendelse h = historikk.Find(x => x.flaskeId == f.id && x.type == Hendelsestype.FlaskeTattUt);
            RectTransform rad = Flaskerad(Tekster.Navn(f.status), h == null ? "" : Vinmeny.Slatt(Vinhistorikk.Tid(h), h.hvem, h.notat));
            Ui.Knapp(rad, "Angre", () => meny.Kjor(() => meny.Samling.SettTilbakeAsync(f.id), "Flasken er tilbake, uten fast plass."));
        }

        Overskrift("Historikk");
        foreach (Hendelse h in historikk.Take(12)) Vinhistorikk.Linje(innhold, h, null);
    }

    /// <summary>Det kildene sier om akkurat denne vinen, og generelle råd bare der de ikke sier noe.</summary>
    void VisKunnskap(Vin v)
    {
        Vinopplysning o = Vinopplysninger.Finn(v);
        Vinstil s = Vinkunnskap.Stil(v);
        if (o != null)
        {
            Overskrift("Om denne vinen");
            Image om = Ui.Boks("Opplysninger", innhold, Ui.Flate);
            Ui.Kolonne(om, 10f, 28, 20);
            foreach (var r in Opplysninger(v, o)) Opplysning(om.transform, r.navn, r.verdi);
            string forbehold = Vinopplysninger.Forbehold(v, o);
            if (forbehold != "") Ui.Skrift(om.transform, forbehold, Ui.Liten, Ui.Dempet);
            RectTransform kilder = Ui.Rad(Ui.Ny("Kilder", om.transform), 12f, 0, 0, TextAnchor.MiddleLeft);
            Ui.Mal(Ui.Skrift(kilder, "Kilder", Ui.Vanlig, Ui.Dempet, TextAnchor.MiddleLeft), 260f);
            foreach (var k in o.Kilder) Ui.Knapp(kilder, k.navn, () => Application.OpenURL(k.adresse));
        }

        List<(string navn, string verdi)> generelt = s == null ? null : Generelt(v, o, s);
        if (generelt != null && generelt.Count == 0) return;
        Overskrift(o == null ? "Mat og servering" : "Vanlig for vinstilen");
        Image kort = Ui.Boks("Kunnskap", innhold, Ui.Flate);
        Ui.Kolonne(kort, 10f, 28, 20);
        if (s == null)
        {
            Ui.Skrift(kort.transform, "Velg vintype under Rediger for å få råd om mat og servering.", Ui.Vanlig, Ui.Dempet);
            return;
        }
        foreach (var r in generelt) Opplysning(kort.transform, r.navn, r.verdi);
        Ui.Skrift(kort.transform, o == null
            ? "Vi har ikke opplysninger om akkurat denne vinen. Dette er generelle råd for vinstilen."
            : "Dette fant vi ikke for akkurat denne vinen, så det er generelle råd for vinstilen.", Ui.Liten, Ui.Dempet);
    }

    /// <summary>Radene kildene har dekning for. Tomme felt tas ikke med.</summary>
    public static List<(string navn, string verdi)> Opplysninger(Vin v, Vinopplysning o) => new List<(string navn, string verdi)>
    {
        ("Passer til", o.passerTil), ("Serveres", o.serveres), ("Tips", o.tips), ("Smak", o.smak),
        ("Lagring", Vinopplysninger.Lagring(v, o, DateTime.Now.Year)), ("Laget", o.laget)
    }.Where(r => r.verdi != "").ToList();

    /// <summary>Råd for stilen, bare for det kildene ikke dekker.</summary>
    public static List<(string navn, string verdi)> Generelt(Vin v, Vinopplysning o, Vinstil s)
    {
        var l = new List<(string navn, string verdi)>();
        if (o == null) l.Add(("Stil", s.navn));
        if (string.IsNullOrEmpty(o?.passerTil))
        {
            l.Add(("Passer til", PasserTil(s)));
            l.Add(("Til hverdags", s.hverdag));
            l.Add(("Spesiell middag", s.spesielt));
        }
        if (string.IsNullOrEmpty(o?.serveres)) l.Add(("Serveres", s.temperatur));
        if (string.IsNullOrEmpty(o?.tips)) l.Add(("Tips", s.servering));
        if (string.IsNullOrEmpty(o?.smak)) l.Add(("Smak", s.smak));
        if (o == null || Vinopplysninger.Lagring(v, o, DateTime.Now.Year) == "") l.Add(("Lagring", Vinkunnskap.Lagring(v, s, DateTime.Now.Year)));
        return l;
    }

    void Overskrift(string tekst) => Ui.Mal(Ui.Skrift(innhold, tekst, Ui.Stor, Ui.Lys, TextAnchor.LowerLeft, true), -1f, 64f);

    /// <summary>Matrettene stilen passer til, de beste først.</summary>
    public static string PasserTil(Vinstil s) => string.Join(", ", s.mat.OrderByDescending(m => m.poeng)
        .Select((m, i) => i == 0 ? Vinkunnskap.Navn(m.rett) : Vinkunnskap.Navn(m.rett).ToLowerInvariant()));

    public static void Opplysning(Transform f, string navn, string verdi, float merkebredde = 260f, int storrelse = Ui.Vanlig, Color? farge = null)
    {
        RectTransform rad = Ui.Rad(Ui.Ny(navn, f), 16f, 0, 0, TextAnchor.UpperLeft);
        Ui.Mal(Ui.Skrift(rad, navn, storrelse, Ui.Dempet, TextAnchor.UpperLeft), merkebredde);
        Text t = Ui.Skrift(rad, verdi == "" ? "Ikke fylt ut" : verdi, storrelse, verdi == "" ? new Color(Ui.Dempet.r, Ui.Dempet.g, Ui.Dempet.b, 0.6f) : farge ?? Ui.Lys, TextAnchor.UpperLeft);
        t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    RectTransform Flaskerad(string tittel, string under)
    {
        Image b = Ui.Boks("Flaske", innhold, Ui.Kort);
        RectTransform rad = Ui.Rad(b, 14f, 24, 14);
        RectTransform tekst = Ui.Kolonne(Ui.Ny("Tekst", rad), 4f, 0, 0, TextAnchor.MiddleLeft);
        var l = tekst.gameObject.AddComponent<LayoutElement>();
        l.minWidth = l.preferredWidth = 0f;
        l.flexibleWidth = 1f;
        l.minHeight = 64f;
        Ui.Skrift(tekst, tittel, Ui.Vanlig, Ui.Lys);
        if (under != "") Ui.Skrift(tekst, under, Ui.Liten, Ui.Dempet);
        return rad;
    }

    static string Kjop(Flaske f)
    {
        string dato = f.kjopsdato == "" ? "" : "kjøpt " + Vinskjema.VisDato(f.kjopsdato);
        string pris = f.prisOre == Flaske.UkjentPris ? "" : Vinskjema.VisPris(f.prisOre) + " kr";
        return Vinmeny.Slatt(dato, pris);
    }

    void Flytt(Flaske f)
    {
        meny.Bytt(new Plassvelger(meny, "Hvor skal flasken stå?", meny.Samling.FinnVin(f.vinId).type, 1, new[] { f.plass, f.ekstraPlass }, f,
            (plasser, bred) => meny.Kjor(() => meny.Samling.FlyttAsync(f.id, plasser.Count > 0 ? plasser[0] : "", bred ? plasser[1] : ""), "Flasken er flyttet.",
                _ => meny.Bytt(Igjen()))) { Forrige = Igjen });
    }

    void TaUt(Vin v, Flaske f)
    {
        void Ut(bool drukket) => meny.Kjor(() => meny.Samling.TaUtAsync(f.id, drukket), drukket ? "Registrert som drukket." : "Flasken er fjernet.");
        meny.Velg($"Ta ut {Vinmeny.Navn(v)}?", Vinmeny.Sted(f) + ". Du kan angre det senere.",
            ("Den er drukket", () => Ut(true)), ("Fjernet av annen grunn", () => Ut(false)), ("Avbryt", null));
    }
}

/// <summary>Kjøpsdato, pris og notater for én flaske.</summary>
public class Flaskeskjema : Vinmeny.Side
{
    readonly Vinmeny meny;
    readonly Flaske flaske;
    readonly InputField dato, pris, notater;
    readonly string start;

    public Flaskeskjema(Vinmeny meny, Flaske flaske)
    {
        this.meny = meny;
        this.flaske = flaske;
        RectTransform side = Ui.Kolonne(meny.NySide("Flaskeskjema"), 20f);
        Rot = side.gameObject;
        RectTransform topp = Ui.Rad(Ui.Ny("Topp", side), 20f);
        Ui.Knapp(topp, "Avbryt", meny.Tilbake);
        Ui.Mal(Ui.Skrift(topp, $"{Vinmeny.Navn(meny.Samling.FinnVin(flaske.vinId))}, {Vinmeny.Sted(flaske)}", Ui.Stor, Ui.Lys, TextAnchor.MiddleLeft, true), -1f, 64f, 1f);
        Ui.Knapp(topp, "Lagre", Lagre, Ui.Vinrod);
        RectTransform to = Vinskjema.To(side);
        dato = Vinskjema.Felt(to, "Kjøpsdato", "dd.mm.åååå", Vinskjema.VisDato(flaske.kjopsdato));
        pris = Vinskjema.Felt(to, "Pris", "Kroner", flaske.prisOre == Flaske.UkjentPris ? "" : Vinskjema.VisPris(flaske.prisOre));
        notater = Vinskjema.Felt(side, "Notater om flasken", "For eksempel hvor den er kjøpt", flaske.notater, InputField.ContentType.Standard, true);
        start = Innhold();
    }

    string Innhold() => $"{dato.text}|{pris.text}|{notater.text}";

    public override bool KanLukkes() => Innhold() == start || meny.SporOmForkast();

    void Lagre()
    {
        if (!Vinskjema.LesDato(dato.text, out string kjopt)) { meny.Meld("Skriv kjøpsdatoen som dd.mm.åååå."); return; }
        if (!Vinskjema.LesPris(pris.text, out int ore)) { meny.Meld("Prisen må være et tall, for eksempel 249,90."); return; }
        flaske.kjopsdato = kjopt;
        flaske.prisOre = ore;
        flaske.notater = notater.text;
        meny.Kjor(() => meny.Samling.RedigerFlaskeAsync(flaske), "Lagret.", _ => meny.GaTilbake());
    }
}

/// <summary>De siste hendelsene i hele samlingen.</summary>
public class Vinhistorikk : Vinmeny.Side
{
    readonly Vinmeny meny;
    readonly RectTransform innhold;

    public Vinhistorikk(Vinmeny meny)
    {
        this.meny = meny;
        RectTransform side = Ui.Kolonne(meny.NySide("Historikk"), 16f);
        Rot = side.gameObject;
        RectTransform topp = Ui.Rad(Ui.Ny("Topp", side), 24f);
        Ui.Knapp(topp, "Tilbake", meny.Tilbake);
        Ui.Skrift(topp, "Siste hendelser", Ui.Stor, Ui.Lys, TextAnchor.MiddleLeft, true);
        innhold = Ui.Rull(side, 12f, out ScrollRect rull);
        Ui.Mal(rull, -1f, -1f, 1f, 1f);
    }

    public override void Oppdater()
    {
        Ui.Tom(innhold);
        foreach (Hendelse h in meny.Samling.Historikk().Take(100)) Linje(innhold, h, meny.Samling.FinnVin(h.vinId));
    }

    public static string Tid(Hendelse h) =>
        DateTime.TryParse(h.tid, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime t)
            ? t.ToLocalTime().ToString("dd.MM.yyyy HH.mm", CultureInfo.InvariantCulture) : "";

    /// <summary>vin er null når det er tydelig av siden hvilken vin det gjelder.</summary>
    public static void Linje(Transform f, Hendelse h, Vin vin)
    {
        RectTransform rad = Ui.Rad(Ui.Ny("Hendelse", f), 20f, 0, 2, TextAnchor.UpperLeft);
        Ui.Mal(Ui.Skrift(rad, Tid(h), Ui.Liten, Ui.Dempet, TextAnchor.UpperLeft), 210f);
        Ui.Mal(Ui.Skrift(rad, h.hvem, Ui.Liten, Ui.Gull, TextAnchor.UpperLeft), 200f);
        string hva = Hva(h) + (h.notat == "" ? "" : $" ({h.notat})");
        Ui.Skrift(rad, vin == null ? hva : $"{Vinmeny.Navn(vin)}: {char.ToLowerInvariant(hva[0])}{hva.Substring(1)}", Ui.Liten, Ui.Lys, TextAnchor.UpperLeft)
            .gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    static string Hva(Hendelse h)
    {
        string fra = Plassregister.Finn(h.fraPlass)?.Visningsnavn ?? "ingen fast plass", til = Plassregister.Finn(h.tilPlass)?.Visningsnavn ?? "ingen fast plass";
        switch (h.type)
        {
            case Hendelsestype.VinRegistrert: return "Registrert";
            case Hendelsestype.VinRedigert: return "Opplysningene er endret";
            case Hendelsestype.FlaskeLagtTil: return $"Flaske lagt til, {til}";
            case Hendelsestype.FlaskeFlyttet: return $"Flaske flyttet fra {fra} til {til}";
            case Hendelsestype.FlaskeTattUt: return $"Flaske tatt ut fra {fra}";
            case Hendelsestype.FlaskeSattTilbake: return $"Flaske satt tilbake, {til}";
            default: return "Flaskens opplysninger er endret";
        }
    }
}
