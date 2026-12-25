using System;
using System.Collections.Generic;
using System.Linq;
using static Hytte.Kjeller.Matrett;

namespace Hytte.Kjeller
{
    /// <summary>
    /// Det kildene sier om én bestemt vin. Tomme felt betyr at vi ikke fant noe, og skal aldri fylles med gjetning.
    /// Tekstene er skrevet med egne ord. Kildene er «navn|adresse».
    /// </summary>
    public class Vinopplysning
    {
        /// <summary>Ord som alle må finnes i produsent og navn, skrevet slik Sok.Normaliser gjør dem.</summary>
        public string nokkel = "";
        public Vintype type;
        public int argang;
        public string druer = "", omrade = "", laget = "", smak = "", passerTil = "", serveres = "", tips = "", lagring = "", merk = "";
        public Matrett[] retter = new Matrett[0];
        /// <summary>Drikkevindu fra kilden, i årstall. 0 og 0 når ingen er funnet.</summary>
        public int fra, til;
        public string[] kilder = new string[0];

        public IEnumerable<(string navn, string adresse)> Kilder => kilder.Select(k => (k.Split('|')[0], k.Split('|')[1]));
        public List<string> Drueliste => druer.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    /// <summary>Opplysninger om vinene i samlingen, slått opp på nettet i desember 2026.</summary>
    public static class Vinopplysninger
    {
        /// <summary>Null når vinen ikke er slått opp.</summary>
        public static Vinopplysning Finn(Vin v)
        {
            string tekst = $" {Sok.Normaliser($"{v.produsent} {v.navn}")} ";
            List<Vinopplysning> treff = Alle.Where(o => (v.type == o.type || v.type == Vintype.Ukjent) && o.nokkel.Split(' ').All(ord => tekst.Contains($" {ord} "))).ToList();
            return treff.Find(o => o.argang == v.argang) ?? treff.FirstOrDefault();
        }

        /// <summary>Sagt fra når opplysningene er fra en annen årgang enn flasken.</summary>
        public static string Forbehold(Vin v, Vinopplysning o)
        {
            string arg = o.argang == v.argang ? "" : o.argang == 0 ? "Opplysningene gjelder utgaven uten årgang." : $"Opplysningene gjelder {o.argang}-årgangen.";
            return string.Join(" ", new[] { arg, o.merk }.Where(t => t != ""));
        }

        /// <summary>Tomt når kildene ikke sier noe om lagring, eller når det gjelder en annen årgang.</summary>
        public static string Lagring(Vin v, Vinopplysning o, int iAr)
        {
            if (o.argang != v.argang) return "";
            if (o.til == 0) return o.lagring;
            string na = iAr < o.fra ? "Den kan gjerne ligge litt til." : iAr > o.til ? "Den er eldre enn det, så smak på den før servering." : "Nå er en god tid å åpne den.";
            return $"Best {o.fra}–{o.til}, ifølge kilden. {na}{(o.lagring == "" ? "" : " " + o.lagring)}";
        }

        public static readonly Vinopplysning[] Alle =
        {
            // --- Italia
            new Vinopplysning { nokkel = "non dos barolo morra", type = Vintype.Rodvin, argang = 2020, druer = "Nebbiolo", omrade = "La Morra i Barolo, Piemonte",
                laget = "3 år på store, gamle eikefat og 2 år på flaske.", smak = "Fast, fyldig og sammensatt, med jordbær, kirsebær, litt rosin, te og tobakk.",
                passerTil = "Storfe, lam og storvilt", retter = new[] { Biff, Lam, Vilt }, kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/p/19143101" } },
            new Vinopplysning { nokkel = "trediberri barolo morra", type = Vintype.Rodvin, argang = 2022, druer = "Nebbiolo", omrade = "La Morra i Barolo, Piemonte",
                laget = "Rundt 21 måneder på store fat av slavonsk eik.", smak = "Fioler, roser og kirsebær, med lakris, tobakk og lær.",
                passerTil = "Langtidsstekt kjøtt, lam, vilt, trøffel og lagret ost", retter = new[] { Biff, Lam, Vilt, Ost }, fra = 2027, til = 2034, kilder = new[] { "67 Wine|https://67wine.com/products/trediberri-barolo-del-comune-di-la-morra-2022-750ml-eta-june-2026" } },
            new Vinopplysning { nokkel = "marchese antinori chianti riserva", type = Vintype.Rodvin, argang = 2023, druer = "Sangiovese", omrade = "Chianti Classico, Toscana",
                laget = "Nesten bare sangiovese, fra eiendommen Tignanello. Ett år på flaske før salg.", smak = "Mørke kirsebær, bringebær og fioler. Myke tanniner og et hint av sjokolade til slutt.",
                merk = "Må ikke forveksles med vinen Tignanello.", kilder = new[] { "Antinori|https://www.antinori.it/en/vino/marchese-antinori-en/" } },
            new Vinopplysning { nokkel = "cantine di ora amicale", type = Vintype.Rodvin, argang = 2019, druer = "Corvina, Rondinella, Molinara", omrade = "Veneto",
                laget = "Laget med delvis tørkede druer. Het tidligere Amicone.", smak = "Kirsebær og tørket frukt, med et røykfylt kaffepreg.",
                passerTil = "Storfe, lam, storvilt og langtidsstekt and", retter = new[] { Biff, Lam, Vilt }, merk = "Matrådene er skrevet for 2020-årgangen.",
                kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Italia/Veneto/Cant-di-Ora-Amicale-Veneto-Rosso-2020/p/5472401", "Natalie MacLean|https://www.nataliemaclean.com/winepicks/wine-reviews/cantine-di-ora-amicale-2020/356425" } },
            new Vinopplysning { nokkel = "casa marzoni appassimento", type = Vintype.Rodvin, argang = 2024, druer = "Primitivo, Negroamaro, Malvasia", omrade = "Puglia",
                laget = "Laget av tørkede druer. 14,5 % alkohol.", smak = "Mørke kirsebær, plomme og rosin, med pepper, sjokolade og vanilje.",
                passerTil = "Lam og storfe, særlig fra grillen", retter = new[] { Biff, Lam }, serveres = "16–18 °C", merk = "Druene er oppgitt for 2025-årgangen.", kilder = new[] { "Systembolaget|https://www.systembolaget.se/7357001" } },
            new Vinopplysning { nokkel = "casalforte amarone", type = Vintype.Rodvin, argang = 2018, druer = "Corvina, Rondinella, Corvinone", omrade = "Valpolicella, Veneto",
                laget = "Druene tørkes til januar. Minst to år på eikefat.", smak = "Fyldig og myk, med kirsebærsyltetøy, kanel, vanilje og kaffe.",
                passerTil = "Vilt, grillet rødt kjøtt, retter med trøffel og lagret ost", retter = new[] { Biff, Vilt, Ost, Pasta }, serveres = "18–20 °C", merk = "Mat og temperatur er oppgitt for 2020-årgangen.",
                kilder = new[] { "Vino.com|https://www.vino.com/en/dettaglio/amarone-della-valpolicella-docg-casalforte-2018.html", "Vino.com (2020)|https://www.vino.com/en/dettaglio/amarone-della-valpolicella-docg-casalforte-2020.html?st=it" } },
            new Vinopplysning { nokkel = "inspira bardolino", type = Vintype.Rodvin, argang = 2020, druer = "Corvina, Rondinella, Molinara", omrade = "Bardolino, Veneto",
                laget = "12,5 % alkohol.", merk = "Vi fant bare druer og alkohol for denne vinen.", kilder = new[] { "Vivino|https://www.vivino.com/it/enoitalia-inspira-bardolino/w/11898044" } },
            new Vinopplysning { nokkel = "kofererhof riesling r", type = Vintype.Hvitvin, argang = 2024, druer = "Riesling", omrade = "Valle Isarco, Alto Adige",
                laget = "Fra vinmarker på rundt 700 meter.", smak = "Sitron, grapefrukt, timian og sitronverbena.", merk = "Smaken er beskrevet for 2018-årgangen.",
                kilder = new[] { "Skurnik|https://www.skurnik.com/sku/riesling-r-valle-isarco-kofererhof-4/", "James Suckling|https://www.jamessuckling.com/tasting-notes/134564/kofererhof-riesling-alto-adige-valle-isarco-2018" } },
            new Vinopplysning { nokkel = "ginestraia pigato", type = Vintype.Hvitvin, argang = 2025, druer = "Pigato", omrade = "Riviera Ligure di Ponente, Liguria",
                laget = "13,5 % alkohol.", smak = "Moden frukt, sitrus og hvit fersken, med honning, pære og litt smør til slutt.", passerTil = "Aperitiff, skalldyr og fisk", retter = new[] { Fisk },
                lagring = "Klar til å drikkes nå, og ikke egnet for lagring.", kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Italia/Liguria/Riviera-Ligure-di-Ponente/La-Ginestraia-Rivera-Ligure-di-Ponente-Pigato-2025/p/1622601" } },
            new Vinopplysning { nokkel = "marco carpineti moro", type = Vintype.Hvitvin, argang = 2024, druer = "Greco moro, Greco giallo", omrade = "Lazio",
                smak = "Frisk og fruktig, med mineraler og lang ettersmak.", passerTil = "Fisk og lyst kjøtt", retter = new[] { Fisk }, merk = "Druene er oppgitt for 2016-årgangen. En annen kilde nevner bare greco moro.",
                kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/p/14146301", "My Wine Store|https://www.mywinestore.it/en/lazio/1066-moro.html" } },

            // --- Frankrike, rødt
            new Vinopplysning { nokkel = "graillot crozes hermitage", type = Vintype.Rodvin, argang = 2023, druer = "Syrah", omrade = "Crozes-Hermitage, Rhône",
                laget = "Hele drueklaser, gjæret i betong og lagret på brukte eikefat.", smak = "Røde bær, fioler, lakris og sedertre, med et hint av blyantspon.",
                passerTil = "Storfe, lam og storvilt", retter = new[] { Biff, Lam, Vilt }, fra = 2026, til = 2032, merk = "Matrådene er skrevet for 2022-årgangen.",
                kilder = new[] { "Farr Vintners|https://farrvintners.com/wine.php?wine=120392", "Vinmonopolet|https://www.vinmonopolet.no/Land/Frankrike/Rh%C3%B4ne/Crozes-Hermitage/Graillot-Crozes-Hermitage-2022/p/19089801" } },
            new Vinopplysning { nokkel = "sejour becot", type = Vintype.Rodvin, argang = 2021, druer = "Merlot, Cabernet franc, Cabernet sauvignon", omrade = "Saint-Émilion, Bordeaux",
                laget = "85 % merlot, 13 % cabernet franc og 2 % cabernet sauvignon.", smak = "Middels til fyldig, med fløyelsmyk struktur.", fra = 2026, til = 2046,
                kilder = new[] { "Grand Cru Wijnen|https://www.grandcruwijnen.nl/en/2021-chateau-beau-sejour-becot", "Wine Cellar Insider|https://www.thewinecellarinsider.com/2024/03/2021-st-emilion-in-bottle-wine-guide-150-best-wines-pt-1-wines-a-f/" } },
            new Vinopplysning { nokkel = "chasse spleen", type = Vintype.Rodvin, argang = 2022, druer = "Cabernet sauvignon, Merlot, Petit verdot, Cabernet franc", omrade = "Moulis-en-Médoc, Bordeaux",
                laget = "54 % cabernet sauvignon og 39 % merlot. 40 % nye eikefat.", smak = "Solbær, plomme, oliven og lær, med krydret eik og faste, fine tanniner.",
                passerTil = "Storfe, lam, and, vilt, sopp og ost", retter = new[] { Biff, Lam, Vilt, Ost, Pasta }, serveres = "Rundt 15–16 °C", tips = "Dekanter i 1–2 timer når den er ung.", fra = 2028, til = 2038,
                kilder = new[] { "Wine.com|https://www.wine.com/product/chateau-chasse-spleen-2022/4125869", "Wine Cellar Insider|https://www.thewinecellarinsider.com/bordeaux-wine-producer-profiles/bordeaux/haut-medoc-lesser-appellations/chasse-spleen/" } },
            new Vinopplysning { nokkel = "fourcas dupre", type = Vintype.Rodvin, argang = 2023, druer = "Cabernet sauvignon, Merlot", omrade = "Listrac-Médoc, Bordeaux",
                laget = "12 måneder på fat, 30 % nye.", smak = "Kirsebær og krydrede solbær, med oliven, paprika og sedertre.",
                passerTil = "Lammestek med rosmarin, andebryst, entrecôte og gryteretter", retter = new[] { Biff, Lam }, serveres = "16–18 °C", tips = "Dekanter den, for den åpner seg sakte.", fra = 2029, til = 2036,
                lagring = "Kritikerne er uenige om når den er best.", merk = "Servering er oppgitt for eldre årganger.", kilder = new[] { "Hachette|https://www.hachette-vins.com/guide-vins/les-vins/ch-fourcas-dupre-2023-2027/202799137/", "James Suckling|https://www.jamessuckling.com/tasting-notes/305314/chateau-fourcas-dupre-listrac-medoc-2023", "Delectable|https://delectable.com/wine/chateau-fourcas-dupre/listrac-medoc-red-bordeaux-blend", "Vinothèque de Bordeaux|https://vinotheque-bordeaux.com/bordeaux/5906-76659-chateau-fourcas-dupre-.html" } },
            new Vinopplysning { nokkel = "potensac", type = Vintype.Rodvin, argang = 2012, druer = "Merlot, Cabernet sauvignon, Cabernet franc", omrade = "Médoc, Bordeaux",
                laget = "48 % merlot, 33 % cabernet sauvignon og 19 % cabernet franc.", smak = "Solbær, mørke kirsebær og plomme, med krydder, mentol og faste tanniner.",
                passerTil = "Storfe, lam, and, vilt og stekt kylling", retter = new[] { Biff, Lam, Vilt }, serveres = "Rundt 15–16 °C", tips = "Eldre flasker trenger bare kort dekantering, for å skille ut bunnfall.", fra = 2016, til = 2022,
                kilder = new[] { "Farr Vintners|https://www.farrvintners.com/wine.php?preset=2&wine=34779", "Wine Cellar Insider|https://www.thewinecellarinsider.com/bordeaux-wine-producer-profiles/bordeaux/haut-medoc-lesser-appellations/chateau-potensac-haut-medoc-bordeaux-wine/" } },
            new Vinopplysning { nokkel = "hureau lisagathe", type = Vintype.Rodvin, argang = 2022, druer = "Cabernet franc", omrade = "Saumur-Champigny, Loire",
                laget = "Fra gamle vinstokker. Den av husets viner som tåler lagring best.", smak = "Frisk og saftig, med mørke bær, pepper, lakris, paprika og litt brennesle.",
                passerTil = "Storfe og småvilt", retter = new[] { Biff, Vilt }, lagring = "Kan drikkes nå, men tåler lagring.", kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Frankrike/Loire/Saumur-Champigny/Ch-du-Hureau-Saumur-Champigny-Lisagathe-2022/p/19671901", "Highbury Vintners|https://highburyvintners.co.uk/products/chateau-du-hureau-saumur-champigny-lisagathe-2019" } },

            // --- Frankrike, hvitt
            new Vinopplysning { nokkel = "arlaud oka", type = Vintype.Hvitvin, argang = 2024, druer = "Aligoté", omrade = "Bourgogne",
                laget = "11,5 % alkohol.", smak = "Tørr, lang og frisk, med eple, flint, steinfrukt og et salt preg.", passerTil = "Skalldyr, fisk og lyst kjøtt", retter = new[] { Fisk }, fra = 2025, til = 2030,
                merk = "Matrådene er skrevet for 2025-årgangen.", kilder = new[] { "DN|https://www.dn.no/smak/vin/cyprien-arlaud-oka-aligote/4-1-250844", "Vinmonopolet|https://www.vinmonopolet.no/Land/Frankrike/Burgund/Bourgogne-Aligot%C3%A9/Cyprien-Arlaud-OKA-Aligot%C3%A9-2025/p/19923801" } },
            new Vinopplysning { nokkel = "val mercy chablis jouan", type = Vintype.Hvitvin, argang = 2024, druer = "Chardonnay", omrade = "Chablis Premier Cru, Bourgogne",
                smak = "Eple, sitrus og steinfrukt, med mineraler, nøtt og litt smør.", passerTil = "Aperitiff, skalldyr og fisk", retter = new[] { Fisk }, merk = "Smak og mat er beskrevet for 2025-årgangen.",
                kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Frankrike/Burgund/Chablis-Premier-Cru/Ch-du-Val-de-Mercy-Chablis-Premier-Cru-C%C3%B4te-de-Jouan-2025/p/1428601" } },
            new Vinopplysning { nokkel = "jobard rully villerange", type = Vintype.Hvitvin, argang = 2023, druer = "Chardonnay", omrade = "Rully, Bourgogne",
                laget = "Fra gamle, sørvendte vinstokker.", smak = "Kremet og lang, med gult eple, voks, ristet brød og eik.", fra = 2025, til = 2028, kilder = new[] { "DN|https://www.dn.no/smak/vin/claudie-jobard-rully-en-villerange/4-1-254267" } },
            new Vinopplysning { nokkel = "bellene saint romain blanc", type = Vintype.Hvitvin, argang = 2024, druer = "Chardonnay", omrade = "Saint-Romain, Bourgogne",
                laget = "Fra rundt 55 år gamle vinstokker. 12,5 % alkohol.", smak = "Bakt sitron, voks og lett eik, med mineraler og en lang, nesten salt avslutning.", passerTil = "Skalldyr, fisk og lyst kjøtt", retter = new[] { Fisk }, fra = 2026, til = 2030,
                merk = "Matrådene er skrevet for 2022-årgangen.", kilder = new[] { "DN|https://www.dn.no/smak/vin/domaine-de-bellene-saint-romain-vv/4-1-255990", "Vinmonopolet|https://www.vinmonopolet.no/Land/Frankrike/Domaine-de-Bellene-Saint-Romain-Vieilles-Vignes-2014/p/1966201" } },
            new Vinopplysning { nokkel = "lesprit chevalier blanc", type = Vintype.Hvitvin, argang = 2023, druer = "Sauvignon blanc, Sémillon", omrade = "Pessac-Léognan, Bordeaux",
                laget = "65 % sauvignon blanc og 35 % sémillon. 18 måneder på bunnfallet, på fransk eik.", smak = "Hvite blomster, kandisert sitrus, grønt eple, pære og urter, med et salt preg.", kilder = new[] { "Decántalo|https://www.decantalo.com/no/en/l-esprit-de-chevalier-blanc.html" } },
            new Vinopplysning { nokkel = "natter sancerre grange montigny", type = Vintype.Hvitvin, argang = 2024, druer = "Sauvignon blanc", omrade = "Sancerre, Loire",
                smak = "Blomster, moden gul frukt og lang ettersmak.", passerTil = "Skalldyr, fisk og lyst kjøtt", retter = new[] { Fisk }, merk = "Smak og mat er beskrevet for 2017-årgangen.", kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/p/4435301" } },
            new Vinopplysning { nokkel = "moreau gloire chablis", type = Vintype.Hvitvin, argang = 2025, druer = "Chardonnay", omrade = "Chablis, Bourgogne",
                smak = "Frisk og salt, med mandarin, ananas, mandel og mineraler.", passerTil = "Laks, tunfisk, sushi, fjærkre og geitost", retter = new[] { Fisk, Ost }, serveres = "12–14 °C", lagring = "Kan lagres i opptil rundt fem år.",
                merk = "Beskrevet for årgangene 2021 og 2022.", kilder = new[] { "Boisset|https://s3.amazonaws.com/boissetcollectionweb-assets/pdfs/tech-sheets/chablis__gloire_de_chablis_2021.pdf" } },
            new Vinopplysning { nokkel = "deiss ribeauville", type = Vintype.Hvitvin, argang = 2023, druer = "Riesling, Sylvaner, Pinot blanc", omrade = "Ribeauvillé, Alsace",
                smak = "Tett og mineralsk, med blomster og hvit frukt.", passerTil = "Ferskvannsfisk i fløtesaus, reker og sjøkreps", retter = new[] { Fisk }, serveres = "10–12 °C", lagring = "Kan lagres i 1–10 år.",
                kilder = new[] { "Bauraulac Vins|https://www.bauraulacvins.ch/en/p/white-wines/france/alsace/ribeauville-2023-11184723.html" } },
            new Vinopplysning { nokkel = "matrot meursault", type = Vintype.Hvitvin, argang = 2024, druer = "Chardonnay", omrade = "Meursault, Bourgogne",
                smak = "Kremet, med gult eple, sitrondrops, smør, nøtter og eik.", passerTil = "Skalldyr, fisk og lyst kjøtt", retter = new[] { Fisk }, fra = 2026, til = 2036, kilder = new[] { "DN|https://www.dn.no/smak/vin/matrot-meursault/4-1-261611", "Vinmonopolet|https://www.vinmonopolet.no/Land/Frankrike/Burgund/Meursault/Matrot-Meursault-2023/p/3316301" } },
            new Vinopplysning { nokkel = "prunier bonheur auxey duresses", type = Vintype.Hvitvin, argang = 2021, druer = "Chardonnay", omrade = "Auxey-Duresses, Bourgogne",
                laget = "To teiger med rundt 65 år gamle vinstokker, helt inntil Meursault.", smak = "Stram og mineralsk, med en smøraktig avslutning.", lagring = "Produsentens ark anslår 3–5 års lagring.", kilder = new[] { "House of Townend|https://www.houseoftownend.com/product/specsheet/auxey-duresses-vieilles-vignes-2022-domaine-prunier-bonheur" } },
            new Vinopplysning { nokkel = "trimbach hommage hubert riesling", type = Vintype.Hvitvin, argang = 2023, druer = "Riesling", omrade = "Alsace",
                laget = "Laget én gang, til minne om Hubert Trimbach. 13 % alkohol.", smak = "Tørr, med rødt eple, hvit fersken, rosa grapefrukt og hvit pepper.", passerTil = "Skalldyr, fisk og lyst kjøtt", retter = new[] { Fisk }, serveres = "8–10 °C", fra = 2026, til = 2036,
                kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Frankrike/Alsace/Trimbach-Hommage-%C3%A0-Hubert-Trimbach-Riesling-2023/p/20301501", "Systembolaget|https://www.systembolaget.se/produkt/vin/trimbach-9385501/", "The Wine Society|https://www.thewinesociety.com/product/hommage-a-hubert-trimbach-riesling-domaine-trimbach-2023-en.aspx" } },

            // --- Musserende
            new Vinopplysning { nokkel = "coutelas louis victor", type = Vintype.Musserende, druer = "Chardonnay, Pinot noir, Meunier", omrade = "Champagne",
                laget = "Grunnvinen er gjæret på eikefat, og flere årganger er blandet.", smak = "Kremet og saftig, med modent eple, sitrus, kjeks og et preg av vanilje fra eika.", passerTil = "Aperitiff, skalldyr og fisk", retter = new[] { Fisk },
                kilder = new[] { "Hachette|https://www.hachette-vins.com/guide-vins/les-vins/a-d-coutelas-extra-brut-louis-victor-fut-de-chene-2024/202421120/", "Vinmonopolet|https://www.vinmonopolet.no/Land/Frankrike/Champagne/FEILREG%3AA-D-Coutelas-Louis-Victor/p/10509505" } },
            new Vinopplysning { nokkel = "clouet v6", type = Vintype.Musserende, druer = "Pinot noir", omrade = "Bouzy Grand Cru, Champagne",
                laget = "Seks år på bunnfallet. 4,5 gram sukker per liter, altså svært tørr.", smak = "Modent eple, sitrus, kjeks og mineraler.", kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Frankrike/Champagne/Andr%C3%A9-Clouet-V6-Exp%C3%A9rience/p/10901901" } },
            new Vinopplysning { nokkel = "collery rose", type = Vintype.Musserende, druer = "Pinot noir, Chardonnay", omrade = "Aÿ Grand Cru, Champagne",
                laget = "89 % pinot noir og 11 % chardonnay. 6 gram sukker per liter.", smak = "Tørket jordbær og grønt epleskall, med litt tannin.", passerTil = "Fine kjøttretter",
                kilder = new[] { "Master of Malt|https://www.masterofmalt.com/champagne/champagne-collery/champagne-collery-rose-champagne/", "Gault&Millau|https://fr.gaultmillau.com/en/wineries/collery/nv-brut-rose-bsa", "Essi Avellan|https://essiavellan.com/wine/collery-grand-cru-rose-nv-base-2018/" } },
            new Vinopplysning { nokkel = "evremond classic cuvee", type = Vintype.Musserende, druer = "Pinot noir, Chardonnay, Meunier", omrade = "Kent, England",
                laget = "Laget av Taittinger i England, med lang lagring på bunnfallet. Druefordelingen varierer mellom utgavene.", smak = "Epleblomst, kaprifol, sitron og ingefær, med litt røyk og flint.", passerTil = "Aperitiff, røkt laks, østers og fish and chips", retter = new[] { Fisk },
                kilder = new[] { "Farr Vintners|https://farrvintners.com/wine.php?wine=119938", "McGrocer|https://mcgrocer.com/products/domaine-evremond-classic-cuvee-nv-english-sparkling-wine-75cl-m202604173" } },
            new Vinopplysning { nokkel = "bouillot perle daurore", type = Vintype.Musserende, druer = "Pinot noir, Chardonnay, Gamay", omrade = "Crémant de Bourgogne",
                smak = "Bringebær, kirsebær og blomster, med et lett preg av ristet brød.", passerTil = "Posjert laks, butterdeigsnacks, tapas og fish and chips", retter = new[] { Fisk }, kilder = new[] { "Natalie MacLean|https://www.nataliemaclean.com/winepicks/wine-reviews/louis-bouillot-perle-daurore-cremant-de-bourgogne-rose/210080" } },
            new Vinopplysning { nokkel = "taittinger brut", type = Vintype.Musserende, druer = "Chardonnay, Pinot noir, Meunier", omrade = "Champagne",
                laget = "40 % chardonnay, 35 % pinot noir og 25 % meunier. 3–4 år i kjelleren.", smak = "Fersken, sitrus og hvite blomster, med brioche og ristet mandel.", passerTil = "Aperitiff, fisk, skalldyr og lette grønnsaksretter", retter = new[] { Fisk }, serveres = "8–10 °C",
                kilder = new[] { "Systembolaget|https://www.systembolaget.se/produkt/vin/taittinger-brut-reserve-742201/" } },

            // --- Spania
            new Vinopplysning { nokkel = "atlantida blanco", type = Vintype.Hvitvin, argang = 2023, druer = "Vijiriega", omrade = "Cádiz, Andalucía",
                laget = "Laget av Alberto Orte. 2022-årgangen lå 18 måneder på eik.", smak = "Sitrus, fersken, appelsinblomst og sjøsprøyt.", passerTil = "Skalldyr, fisk og lyst kjøtt", retter = new[] { Fisk }, merk = "Smaken er beskrevet for 2022-årgangen.",
                kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Spania/Alberto-Orte-Atlantida-Blanco/p/19268601", "Wine.com|https://www.wine.com/product/atlantida-by-alberto-orte-blanco-2022/2124166" } },
            new Vinopplysning { nokkel = "atlantida tintilla", type = Vintype.Rodvin, argang = 2023, druer = "Tintilla de Rota", omrade = "Cádiz, Andalucía",
                laget = "Laget av Alberto Orte, med rundt 18 måneder på fransk eik.", smak = "Røde og mørke bær, kandiserte fioler, rooibos, krydder og litt røyk.", merk = "Beskrevet for en eldre årgang.", kilder = new[] { "Olé & Obrigado|https://oleobrigado.com/wine/846-atlantida-tintilla" } },
            new Vinopplysning { nokkel = "faustino i gran reserva", type = Vintype.Rodvin, argang = 2009, druer = "Tempranillo, Graciano, Mazuelo", omrade = "Rioja",
                laget = "26 måneder på fransk og amerikansk eik, og minst tre år på flaske.", smak = "Mørk, kokt frukt og syltetøy, med krydder, vanilje og bakverk.", passerTil = "Lam, vilt og langtidsstekt lammelår", retter = new[] { Lam, Vilt }, serveres = "18–19 °C", tips = "Dekanter minst 30 minutter før servering.",
                kilder = new[] { "Produsentens ark|https://s3.amazonaws.com/media.sevenfifty.com/marketing_materials/original/11162/Faustino_I_Gran_Reserva_2009.pdf" } },
            new Vinopplysning { nokkel = "galir godello", type = Vintype.Hvitvin, argang = 2025, druer = "Godello", omrade = "Valdeorras, Galicia",
                laget = "Halvparten er gjæret på fat, resten har ligget 5 måneder på ståltank. 13,5 % alkohol.", smak = "Grønt eple, fersken og grapefrukt, med litt nøtt, flint, eik og urter.", kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Spania/Galicia/Valdeorras/Val-do-Galir-Godello-2024/p/10789001" } },
            new Vinopplysning { nokkel = "comando bruja rozas", type = Vintype.Rodvin, argang = 2025, druer = "Garnacha", omrade = "Sierra de Gredos",
                laget = "Fra sandjord av granitt, 900–1200 meter over havet.", smak = "Saftig rød plomme og kirsebær, med rosmarin, sedertre og et steinete preg.", passerTil = "Lyst kjøtt, storfe og lam", retter = new[] { Biff, Lam }, merk = "Smaken er beskrevet for en eldre årgang, maten for 2021.",
                kilder = new[] { "Grand Cru Wijnen|https://www.grandcruwijnen.nl/en/2022-comando-g-la-bruja-de-rozas", "Vinmonopolet|https://www.vinmonopolet.no/Land/Spania/Madrid/Comando-G-La-Bruja-2021/p/16782505" } },
            new Vinopplysning { nokkel = "imperial gran reserva", type = Vintype.Rodvin, argang = 2016, druer = "Tempranillo, Graciano, Mazuelo", omrade = "Rioja",
                laget = "85 % tempranillo. Lages bare i særlig gode år.", smak = "Fyldig og utviklet, med modne bær, krydder, tobakk, lakris og eik.", passerTil = "Storfe, lam og storvilt", retter = new[] { Biff, Lam, Vilt }, fra = 2025, til = 2036, merk = "Matrådene er skrevet for 2011-årgangen.",
                kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Spania/Rioja/Imperial-Gran-Reserva-2016/p/5121201", "DN|https://www.dn.no/smak/vin/imperial-gran-reserva/4-1-129454", "Vinmonopolet (2011)|https://www.vinmonopolet.no/Land/Spania/Rioja/Imperial-Gran-Reserva-2011/p/9512505" } },
            new Vinopplysning { nokkel = "maior mendoza lias", type = Vintype.Hvitvin, argang = 2024, druer = "Albariño", omrade = "Rías Baixas, Galicia",
                laget = "Minst tre måneder på bunnfallet.", smak = "Frisk og lang, med fersken og sitrus.", passerTil = "Skalldyr, fisk og lyst kjøtt", retter = new[] { Fisk }, lagring = "Klar til å drikkes, men kan også lagres.", merk = "Smaken er beskrevet for 2023-årgangen.",
                kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Spania/Galicia/Rias-Baixas/Maior-de-Mendoza-Albari%C3%B1o-Sobre-Lias-2023/p/19178905" } },
            new Vinopplysning { nokkel = "riscal reserva", type = Vintype.Rodvin, argang = 2021, druer = "Tempranillo, Graciano", omrade = "Rioja",
                laget = "20–24 måneder på amerikansk eik. 14,5 % alkohol.", smak = "Moden rød frukt, søtt krydder og vanilje.", passerTil = "Grillet kjøtt", retter = new[] { Biff, Lam }, serveres = "15–17 °C", tips = "Åpne den en time før servering.", kilder = new[] { "Enterwine|https://www.enterwine.com/en/marques-de-riscal-reserva-2021", "12bouteilles|https://www.12bouteilles.com/en/marques-de-riscal/5650-15056-marques-de-riscal-reserva-2021.html" } },
            new Vinopplysning { nokkel = "bosconia reserva", type = Vintype.Rodvin, argang = 2013, druer = "Tempranillo, Garnacha, Graciano, Mazuelo", omrade = "Rioja",
                laget = "80 % tempranillo. Fem år på fat.", smak = "Moden rød frukt, lavendel, tørre blader, appelsinskall og jern.", passerTil = "Stekt og kraftig kjøtt, lam, vilt og ost", retter = new[] { Biff, Lam, Vilt, Ost }, serveres = "18–20 °C", tips = "Dekanter minst 30 minutter før servering.", fra = 2025, til = 2040,
                kilder = new[] { "López de Heredia|https://www.lopezdeheredia.com/english/vinos/bosconiaR.html", "DN|https://www.dn.no/smak/vin/lopez-de-heredia-vina-bosconia/4-1-253251" } },
            new Vinopplysning { nokkel = "suertes marques trenzado", type = Vintype.Hvitvin, argang = 2025, druer = "Listán blanco", omrade = "Valle de la Orotava, Tenerife",
                laget = "Naturlig gjæret i betong og gammel eik, med 10 måneder på bunnfallet.", smak = "Sitrus, blomster og ristet brød.", merk = "Beskrevet for 2024-årgangen. Vi fant ikke noe om navnet «Cruz Santa».", kilder = new[] { "Gismondi|https://gismondionwine.com/tasting-notes/202601/suertes-del-marques-trenzado-2024?note=44099", "SAQ|https://www.saq.com/page/en/saqcom/white-wine/suertes-del-marques-trenzado-valle-de-la-orotava-2016/14044194" } },

            // --- Portugal
            new Vinopplysning { nokkel = "maynards 20", type = Vintype.Sterkvin, druer = "", omrade = "Porto, Douro",
                laget = "Lagret på fat, med en snittalder på 20 år. 109 gram sukker per liter.", smak = "Kandisert appelsinskall, moden jordbær og glaserte kastanjer.", passerTil = "Søte desserter, kaker, crème brûlée, melkesjokolade, nøtter og roquefort", retter = new[] { Dessert, Ost }, serveres = "10–13 °C", tips = "Server den lett avkjølt.",
                lagring = "En åpnet flaske holder seg i 4–6 uker, mørkt og kjølig.", merk = "Temperaturen gjelder tawny portvin generelt.", kilder = new[] { "Wine.com|https://www.wine.com/product/maynards-20-years-old-aged-tawny-port/1318894" } },
            new Vinopplysning { nokkel = "redoma branco", type = Vintype.Hvitvin, argang = 2025, druer = "Rabigato, Códega do Larinho, Viosinho, Donzelinho", omrade = "Douro",
                smak = "Frisk, med et preg av urter.", passerTil = "Sjømat, ovnsbakt fisk og japansk mat", retter = new[] { Fisk }, merk = "Beskrevet for årgangene 2023 og 2024.", kilder = new[] { "Wineonline|https://wineonline.ie/collections/fish/products/redoma-niepoort-branco", "Vinha|https://www.vinha.co.uk/wine/white-wine-niepoort-redoma-2024-75cl-douro-2" } },
            new Vinopplysning { nokkel = "soalheiro alvarinho", type = Vintype.Hvitvin, argang = 2025, druer = "Alvarinho", omrade = "Monção e Melgaço, Vinho Verde",
                laget = "Laget på ståltank, med tid på bunnfallet.", smak = "Fersken, aprikos, sitrus og tropisk frukt, med hvite blomster og mandel.", passerTil = "Sjømat, grillet fisk, lyst kjøtt, lagret ost og asiatisk mat", retter = new[] { Fisk, Ost }, serveres = "8–10 °C", lagring = "God som ung, men kan utvikle seg i noen år.",
                kilder = new[] { "Reserve Wines|https://www.reservewines.co.uk/products/soalheiroalvarinho2025" } },
            new Vinopplysning { nokkel = "taboadella alfrocheiro", type = Vintype.Rodvin, argang = 2022, druer = "Alfrocheiro", omrade = "Dão",
                laget = "2019-årgangen lå 9 måneder på fransk eik.", smak = "Bjørnebær, solbær, plomme og krydder, med eik og fine tanniner.", kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Portugal/D%C3%A3o/Taboadella-Alfrocheiro-Reserva/p/16651601" } },
            new Vinopplysning { nokkel = "taboadella encruzado", type = Vintype.Hvitvin, argang = 2025, druer = "Encruzado", omrade = "Dão",
                smak = "Sitrusskall, grønt eple og urter, med et salt preg.", passerTil = "Aperitiff, skalldyr og fisk", retter = new[] { Fisk }, serveres = "10–12 °C", merk = "Smaken er beskrevet for 2022-årgangen.", kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Portugal/D%C3%A3o/Taboadella-Encruzado-Reserva/p/16653901", "IWSC|https://iwsc.net/results/detail/145272/reserva-encruzado-2022" } },

            // --- Tyskland og Hellas
            new Vinopplysning { nokkel = "kruger rumpf riesling gg", type = Vintype.Hvitvin, argang = 2024, druer = "Riesling", omrade = "Nahe",
                laget = "Fra skiferjord. 12,5 % alkohol, og helt tørr.", smak = "Lang og saftig, med eple, sitrus og steinfrukt, litt krydder, nøtt og flint.", passerTil = "Fisk, lyst kjøtt og svin", retter = new[] { Fisk }, fra = 2025, til = 2033,
                kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Tyskland/Nahe/M%C3%BCnster-Sarmsheim/Kruger-Rumpf-Im-Pitterberg-Riesling-GG-2024/p/7405001", "DN|https://www.dn.no/smak/vin/im-pitterberg-gg/4-1-250096" } },
            new Vinopplysning { nokkel = "mathis chardonnay", type = Vintype.Hvitvin, argang = 2024, druer = "Chardonnay", omrade = "Baden",
                laget = "13 % alkohol.", smak = "Modent eple, sitron og lime, med litt eik, nøtt, smør og krydder.", lagring = "Kan drikkes nå eller lagres.", kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/p/15523201" } },
            new Vinopplysning { nokkel = "mathis spatburgunder tuniberg", type = Vintype.Rodvin, argang = 2022, druer = "Spätburgunder", omrade = "Tuniberg, Baden",
                laget = "Håndplukket og naturlig gjæret, med 18 måneder på brukte franske fat.", smak = "Modne røde bær og litt eik.", lagring = "Kan drikkes nå eller lagres.", kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Tyskland/Baden/Tuniberg/Gebr%C3%BCder-Mathis-Tuniberg-Sp%C3%A4tburgunder-2024/p/16700001" } },
            new Vinopplysning { nokkel = "novus moschofilero", type = Vintype.Hvitvin, druer = "Moschofilero", omrade = "Mantinia, Peloponnes",
                laget = "Fra vinmarker på rundt 650 meter, med tre måneder på bunnfallet.", smak = "Roseblader, mandarin, appelsin og urter.", passerTil = "Grønne salater, sjømatpasta, dampede skalldyr, grillet fisk og geitost", retter = new[] { Fisk, Pasta, Ost }, serveres = "9–12 °C", lagring = "Laget for å drikkes ung.",
                merk = "Beskrevet for 2025-årgangen.", kilder = new[] { "House of Wine|https://www.houseofwine.gr/en/product/a-priori", "Greece and Grapes|https://www.greeceandgrapes.com/en/white-moschofilero-novus-winery-a-priori-2025" } },

            // --- Resten av verden
            new Vinopplysning { nokkel = "bread butter chardonnay", type = Vintype.Hvitvin, argang = 2024, druer = "Chardonnay", omrade = "California",
                laget = "Lagret på amerikansk og fransk eik. 13,5 % alkohol.", smak = "Gult eple, brunet smør, ananas og kardemomme.", passerTil = "Smaksrik fisk og lyst kjøtt, gjerne grillet. Også hummer og krabbekaker", retter = new[] { Fisk }, serveres = "10–12 °C", kilder = new[] { "Systembolaget|https://www.systembolaget.se/produkt/vin/breadbutter-7928001/" } },
            new Vinopplysning { nokkel = "bread butter pinot noir", type = Vintype.Rodvin, argang = 2023, druer = "Pinot noir", omrade = "California",
                laget = "Gjæret på ståltank. 13,5 % alkohol.", smak = "Kirsebær, bringebær og solbær, med vanilje og myk eik.", passerTil = "Braisert storfe, lam, laks, fylt sopp, urtekylling og mild ost", retter = new[] { Biff, Lam, Fisk, Ost }, kilder = new[] { "Wine.com|https://www.wine.com/product/bread-and-butter-pinot-noir-2023/2654707" } },
            new Vinopplysning { nokkel = "hirsch san andreas pinot noir", type = Vintype.Rodvin, argang = 2024, druer = "Pinot noir", omrade = "Fort Ross-Seaview, Sonoma, California",
                laget = "Blandet fra rundt 30 teiger. 13,5 % alkohol.", smak = "Jordbær, kirsebær og appelsinskall, med urter, krydder og silkemyke tanniner.", fra = 2026, til = 2037, kilder = new[] { "DN|https://www.dn.no/smak/vin/hirsch-san-andreas-fault-pinot-noir/4-1-256038", "Vinmonopolet|https://www.vinmonopolet.no/Land/USA/California/Sonoma-Coast/Hirsch-San-Andreas-Fault-Pinot-Noir-2024/p/10277201" } },
            new Vinopplysning { nokkel = "syrocco syrah", type = Vintype.Rodvin, argang = 2021, druer = "Syrah", omrade = "Zenata, Marokko",
                laget = "Økologisk, fra gamle vinstokker. Et samarbeid med Alain Graillot.", smak = "Mørke bær, krydder og nøtter, med lett tannin.", passerTil = "Krydret lammepølse, lammelår, gryteretter og pasta med villsvinragu", retter = new[] { Lam, Vilt, Pasta }, fra = 2023, til = 2026, kilder = new[] { "DN|https://www.dn.no/smak/vin/alain-graillot-thalvin-syrocco/4-1-201809" } },
            new Vinopplysning { nokkel = "grandiosa malbec", type = Vintype.Rodvin, argang = 2023, druer = "Malbec", omrade = "Mendoza",
                smak = "Mørke kirsebær, blåbær og bringebær, med fioler og urter.", passerTil = "Lam, storfe, smaksrike grønnsaksretter, grillede grønnsaker og ost", retter = new[] { Biff, Lam, Ost }, serveres = "16–18 °C", kilder = new[] { "Systembolaget|https://www.systembolaget.se/produkt/vin/7582501/" } },
            new Vinopplysning { nokkel = "weinert chenin blanc", type = Vintype.Hvitvin, argang = 2023, druer = "Chenin blanc", omrade = "Mendoza",
                laget = "12,2 % alkohol.", smak = "Slank, med mandarin, guava, lime og bergamott.", passerTil = "Fisk, kylling og svin", retter = new[] { Fisk }, kilder = new[] { "Vinmonopolet|https://www.vinmonopolet.no/Land/Argentina/Mendoza/Weinert-Chenin-Blanc-2023/p/20119501" } },
        };
    }
}
