using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Skjemaet for en ny vin, for flere flasker av en vin som finnes, og for å rette opplysninger.</summary>
public class Vinskjema : Vinmeny.Side
{
    readonly Vinmeny meny;
    readonly Vin vin;
    readonly bool nyVin, medFlasker;
    readonly InputField navn, produsent, argang, land, region, druer, notater, antall, dato, pris, flaskenotat;
    readonly Text typetekst, plasstekst;
    readonly Ui.Flaskebilde bilde;
    readonly string start;
    List<string> plasser = new List<string>();
    Vintype type;
    byte[] nyttBilde;
    Texture2D nyTekstur;
    bool bildeFjernet;

    /// <param name="fra">Vinen som skal rettes eller få flere flasker. Null for en ny vin.</param>
    public Vinskjema(Vinmeny meny, Vin fra, bool flereFlasker = false)
    {
        this.meny = meny;
        nyVin = fra == null;
        medFlasker = nyVin || flereFlasker;
        vin = fra ?? new Vin();
        type = vin.type;

        RectTransform side = Ui.Kolonne(meny.NySide("Skjema"), 20f);
        Rot = side.gameObject;
        RectTransform topp = Ui.Rad(Ui.Ny("Topp", side), 20f);
        Ui.Knapp(topp, "Avbryt", meny.Tilbake);
        Text tittel = Ui.Skrift(topp, nyVin ? "Legg til vin" : flereFlasker ? "Flere flasker av " + Vinmeny.Navn(vin) : "Rediger " + Vinmeny.Navn(vin),
            Ui.Stor, Ui.Lys, TextAnchor.MiddleLeft, true);
        Ui.Mal(tittel, -1f, 64f, 1f);
        Ui.Knapp(topp, "Lagre", () => Lagre(false), Ui.Vinrod);

        RectTransform kolonner = Ui.Rad(Ui.Mal(Ui.Ny("Kolonner", side), -1f, -1f, 1f, 1f), 40f, 0, 0, TextAnchor.UpperLeft);
        kolonner.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;

        if (nyVin || !flereFlasker)
        {
            RectTransform venstre = Ui.Kolonne(Ui.Mal(Ui.Ny("Bilde", kolonner), Beroring.Aktiv ? 240f : 340f), 14f);
            bilde = new Ui.Flaskebilde(venstre, -1f, Beroring.Aktiv ? 250f : 440f);
            if (Bildefil.KanVelge) Ui.Knapp(venstre, "Velg bilde", VelgBilde);
            Ui.Knapp(venstre, "Fjern bilde", FjernBilde, Ui.Usynlig, -1f, 52f, Ui.Liten);

            Transform midt = Kolonne(kolonner);
            navn = Felt(midt, "Navn", "Navnet på etiketten", vin.navn);
            produsent = Felt(midt, "Produsent", "", vin.produsent);
            RectTransform to = To(midt);
            argang = Felt(to, "Årgang", "Tom uten årgang", vin.argang == 0 ? "" : vin.argang.ToString(), InputField.ContentType.IntegerNumber);
            typetekst = Valgfelt(to, "Type", VelgType);
            to = To(midt);
            land = Felt(to, "Land", "", vin.land);
            region = Felt(to, "Region", "", vin.region);
            druer = Felt(midt, "Druer", "Skill flere med komma", string.Join(", ", vin.druer));
            notater = Felt(midt, "Notater om vinen", "", vin.notater, InputField.ContentType.Standard, true);
            VisType();
        }
        if (medFlasker)
        {
            Transform hoyre = Kolonne(kolonner);
            antall = Felt(hoyre, "Antall flasker", "", "1", InputField.ContentType.IntegerNumber);
            plasstekst = Valgfelt(hoyre, "Plass i skapene", VelgPlass);
            RectTransform to = To(hoyre);
            dato = Felt(to, "Kjøpsdato", "dd.mm.åååå", "");
            pris = Felt(to, "Pris per flaske", "Kroner", "");
            flaskenotat = Felt(hoyre, "Notater om flaskene", "For eksempel hvor de er kjøpt", "", InputField.ContentType.Standard, true);
            VisPlasser();
            antall.onValueChanged.AddListener(_ =>
            {
                if (Antall > 0 && plasser.Count > Antall) plasser = plasser.Take(Antall).ToList();
                VisPlasser();
            });
        }
        start = Innhold();
    }

    // --- Felt ---------------------------------------------------------------------------

    static Transform Kolonne(Transform f)
    {
        RectTransform k = Ui.Rull(f, 14f, out ScrollRect rull);
        Ui.Mal(rull, 0f, -1f, 1f);
        return k;
    }

    public static RectTransform To(Transform f)
    {
        RectTransform r = Ui.Rad(Ui.Ny("To", f), 20f);
        r.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
        return r;
    }

    static RectTransform Merket(Transform f, string merke)
    {
        RectTransform k = Ui.Kolonne(Ui.Ny(merke, f), 4f);
        var l = k.gameObject.AddComponent<LayoutElement>();
        l.preferredWidth = 0f;
        l.flexibleWidth = 1f;
        Ui.Skrift(k, merke, Ui.Liten, Ui.Dempet);
        return k;
    }

    public static InputField Felt(Transform f, string merke, string hint, string verdi, InputField.ContentType type = InputField.ContentType.Standard, bool flere = false) =>
        Ui.Skrivefelt(Merket(f, merke), hint, verdi, type, flere);

    static Text Valgfelt(Transform f, string merke, Action trykk)
    {
        Image b = Ui.Mal(Ui.Boks("Valg", Merket(f, merke), Ui.Feltfarge), -1f, 64f);
        Text t = Ui.Skrift(b.transform, "", Ui.Vanlig, Ui.Lys);
        Ui.Fyll(t, 20f, 0f, 20f);
        Ui.Trykkbar(b, trykk);
        return t;
    }

    void VelgType()
    {
        Vintype[] typer = ((Vintype[])Enum.GetValues(typeof(Vintype))).OrderBy(t => t == Vintype.Ukjent).ToArray();
        meny.Velg("Type", "", typer.Select(t => (Tekster.Navn(t), (Action)(() => BrukType(t)))).ToArray());
    }

    void BrukType(Vintype t)
    {
        type = t;
        VisType();
        if (!medFlasker) return;
        // Rødvin og andre viner har hvert sitt skap
        plasser = plasser.Where(p => Plassregister.Passer(Plassregister.Finn(p), type)).ToList();
        VisPlasser();
    }

    void VisType()
    {
        typetekst.text = Tekster.Navn(type);
        VisBilde();
    }

    int Antall => int.TryParse(antall.text, out int n) ? n : 0;

    /// <summary>Skjemaet skjules mens plassene velges, så det som er skrevet inn, blir stående.</summary>
    void VelgPlass()
    {
        if (Antall < 1)
        {
            meny.Meld("Skriv inn antall flasker først.");
            return;
        }
        meny.VisOver(new Plassvelger(meny, "Hvor skal flaskene stå?", type, Antall, plasser, null, (valgt, _) =>
        {
            plasser = valgt;
            VisPlasser();
            meny.Tilbake();
        }));
    }

    void VisPlasser()
    {
        int uten = Mathf.Max(0, Antall - plasser.Count);
        plasstekst.text = plasser.Count == 0 ? "Velg plass (kan gjøres senere)"
            : plasser.Count == 1 && uten == 0 ? Plassregister.Finn(plasser[0]).Visningsnavn
            : $"{plasser.Count} plassert" + (uten > 0 ? $", {uten} uten fast plass" : "");
    }

    // --- Bilde --------------------------------------------------------------------------

    async void VelgBilde()
    {
        try
        {
            byte[] fil = await Bildefil.VelgAsync();
            if (fil != null && Rot != null) BrukBilde(fil);
        }
        catch (LagringsFeil e) { meny.Meld(e.Message); }
    }

    public void BrukBilde(byte[] jpg)
    {
        nyttBilde = jpg;
        nyTekstur = Bildefil.Tekstur(jpg);
        bildeFjernet = false;
        VisBilde();
    }

    void FjernBilde()
    {
        nyttBilde = null;
        nyTekstur = null;
        bildeFjernet = true;
        VisBilde();
    }

    void VisBilde()
    {
        bilde.Vis(new Vin { type = type, bilde = nyttBilde != null || bildeFjernet ? "" : vin.bilde }, meny.Bilder);
        if (nyTekstur != null) bilde.VisTekstur(nyTekstur);
    }

    // --- Lagre --------------------------------------------------------------------------

    string Innhold()
    {
        var felt = new[] { navn, produsent, argang, land, region, druer, notater, antall, dato, pris, flaskenotat };
        return string.Join("|", felt.Select(f => f == null ? "" : f.text)) + $"|{type}|{string.Join(",", plasser)}|{nyttBilde != null}|{bildeFjernet}";
    }

    public override bool KanLukkes()
    {
        if (Innhold() == start) return true;
        return meny.SporOmForkast();
    }

    void Lagre(bool tillatDuplikat)
    {
        Vin ny = Samlingsregler.Kopi(vin);
        NyeFlasker flasker = null;
        if (navn != null)
        {
            int ar = 0;
            if (argang.text.Trim() != "" && !int.TryParse(argang.text, out ar)) { meny.Meld("Årgangen må være et årstall."); return; }
            ny.navn = navn.text;
            ny.produsent = produsent.text;
            ny.argang = ar;
            ny.type = type;
            ny.land = land.text;
            ny.region = region.text;
            ny.druer = druer.text.Split(',').ToList();
            ny.notater = notater.text;
            if (ny.navn.Trim() == "") { meny.Meld("Vinen må ha et navn."); return; }
        }
        if (medFlasker)
        {
            if (!LesDato(dato.text, out string kjopt)) { meny.Meld("Skriv kjøpsdatoen som dd.mm.åååå."); return; }
            if (!LesPris(pris.text, out int ore)) { meny.Meld("Prisen må være et tall, for eksempel 249,90."); return; }
            flasker = new NyeFlasker { antall = Antall, plasser = plasser, kjopsdato = kjopt, prisOre = ore, notater = flaskenotat.text };
        }

        meny.Kjor(() => LagreAsync(ny, flasker, tillatDuplikat), nyVin ? "Vinen er lagt til." : "Lagret.",
            r =>
            {
                meny.Bytt(new Vindetaljer(meny, r.VinId));
                meny.TilbyRydding();        // en ny vintype kan høre til i det andre skapet
            }, Mislyktes(flasker));
    }

    async Task<Resultat> LagreAsync(Vin ny, NyeFlasker flasker, bool tillatDuplikat)
    {
        Vinsamling s = meny.Samling;
        if (navn != null)
        {
            // Bildet må være på plass før vinen viser til det. Et duplikat skal ikke legge igjen et bilde.
            bool stopper = nyVin && !tillatDuplikat && s.FinnDuplikater(ny).Count > 0;
            if (bildeFjernet) ny.bilde = "";
            if (nyttBilde != null && !stopper)
            {
                ny.bilde = Guid.NewGuid().ToString("N");
                await meny.Kjeller.Bilder.LagreAsync(ny.bilde, nyttBilde);
            }
        }
        if (nyVin) return await s.RegistrerVinAsync(ny, flasker, tillatDuplikat);
        return medFlasker ? await s.LeggTilFlaskerAsync(vin.id, flasker) : await s.RedigerVinAsync(ny);
    }

    Action<Resultat> Mislyktes(NyeFlasker flasker) => r =>
    {
        if (r.VinId != "")
        {
            // Bare noen av flaskene kom med. Vis vinen, så skjemaet ikke lagres en gang til.
            meny.Bytt(new Vindetaljer(meny, r.VinId));
            meny.Velg("Ikke alle flaskene ble lagret", r.Feil, ("Greit", null));
            return;
        }
        if (r.Duplikater.Count == 0) return;
        Vin like = r.Duplikater[0];
        meny.Velg("Vinen er registrert fra før", Vinmeny.Slatt(Vinmeny.Navn(like), like.produsent) + $" har {meny.Samling.AntallPaHytta(like.id)} på hytta.",
            ("Legg flaskene til på den", () => meny.Kjor(() => meny.Samling.LeggTilFlaskerAsync(like.id, flasker), "Flaskene er lagt til.", _ => meny.Bytt(new Vindetaljer(meny, like.id)))),
            ("Registrer som en egen vin", () => Lagre(true)),
            ("Avbryt", null));
    };

    // --- Dato og pris -------------------------------------------------------------------

    public static string VisDato(string iso) =>
        DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) ? d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) : iso;

    public static string VisPris(int ore) => (ore / 100m).ToString(ore % 100 == 0 ? "0" : "0.00", CultureInfo.InvariantCulture).Replace('.', ',');

    public static bool LesDato(string tekst, out string iso)
    {
        iso = "";
        if (string.IsNullOrWhiteSpace(tekst)) return true;
        if (!DateTime.TryParseExact(tekst.Trim(), new[] { "d.M.yyyy", "d.M.yy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)) return false;
        iso = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return true;
    }

    public static bool LesPris(string tekst, out int ore)
    {
        ore = Flaske.UkjentPris;
        string t = (tekst ?? "").Replace(" ", "").Replace("\u00A0", "").Replace("kr", "").Replace(",-", "").Replace(',', '.');
        if (t == "") return true;
        if (!decimal.TryParse(t, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal kroner) || kroner > 1000000m) return false;
        ore = (int)Math.Round(kroner * 100m);
        return true;
    }
}
