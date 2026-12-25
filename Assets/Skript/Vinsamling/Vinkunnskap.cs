using System;
using System.Collections.Generic;
using System.Linq;

namespace Hytte.Kjeller
{
    public enum Matrett { Biff, Lam, Vilt, Fisk, Pasta, Ost, Dessert }

    /// <summary>Hvor godt en vinstil passer til en matrett, og hvorfor.</summary>
    public class Matmatch
    {
        public Matrett rett;
        /// <summary>3 er svært godt, 2 er godt.</summary>
        public int poeng;
        public string hvorfor;
    }

    /// <summary>Generell vinkunnskap om en stil. Sier ingenting om en bestemt flaske.</summary>
    public class Vinstil
    {
        public string navn, smak, temperatur, hverdag, spesielt, servering, lagring;
        /// <summary>Vanlig drikkevindu i år etter årgangen. 0 og 0 når stilen varierer for mye.</summary>
        public int fraAr, tilAr;
        public readonly List<Matmatch> mat = new List<Matmatch>();

        public Vinstil Til(Matrett rett, int poeng, string hvorfor)
        {
            mat.Add(new Matmatch { rett = rett, poeng = poeng, hvorfor = hvorfor });
            return this;
        }
    }

    public class Matforslag
    {
        public Vin vin;
        public Vinstil stil;
        public Matmatch match;
        /// <summary>Hvordan akkurat denne vinen serveres, eller vanlig for stilen når det ikke er kjent.</summary>
        public string temperatur;
    }

    /// <summary>
    /// Finner stilen til en vin ut fra type, druer, region og navn, og hva stilen passer til.
    /// Typen må være registrert. Drua bestemmer mest, og den første drua i listen teller først.
    /// </summary>
    public static class Vinkunnskap
    {
        public static readonly Vinstil LettRod = new Vinstil
        {
            navn = "Lett rødvin", smak = "Røde bær, frisk syre og lite garvestoff.", temperatur = "13–15 °C",
            hverdag = "Kylling, pizza, spekemat og sopp.", spesielt = "And, stekt laks eller lett viltkjøtt.",
            servering = "Litt avkjølt. Trenger vanligvis ikke dekantering.", fraAr = 1, tilAr = 6
        }.Til(Matrett.Fisk, 2, "Lite garvestoff gjør at den kan brukes til laks, ørret og stekt fisk. Mindre egnet til skalldyr.")
         .Til(Matrett.Vilt, 2, "Bær og friskhet kler fugl og lett viltkjøtt.")
         .Til(Matrett.Pasta, 2, "Fin til pasta med sopp, kylling eller lett tomatsaus.")
         .Til(Matrett.Ost, 2, "Myke, milde oster passer best.")
         .Til(Matrett.Lam, 2, "Best til lyse, møre stykker uten tung saus.");

        public static readonly Vinstil MiddelsRod = new Vinstil
        {
            navn = "Middels fyldig rødvin", smak = "Kirsebær, plommer og urter, med tydelig syre og middels garvestoff.", temperatur = "15–17 °C",
            hverdag = "Pasta med kjøttsaus, pizza, lasagne og gryteretter.", spesielt = "Lammestek, helstekt kjøtt og modne, faste oster.",
            servering = "Unge viner kan ha godt av en halvtime i karaffel.", fraAr = 2, tilAr = 8
        }.Til(Matrett.Pasta, 3, "Syren møter tomat, og kroppen holder følge med kjøttsaus.")
         .Til(Matrett.Lam, 3, "Urter og friskhet løfter lammekjøtt, særlig med rosmarin og hvitløk.")
         .Til(Matrett.Biff, 2, "Passer godt, særlig til magrere stykker.")
         .Til(Matrett.Vilt, 2, "Fin til viltgryte og retter med bær og sopp.")
         .Til(Matrett.Ost, 2, "Velg faste, modne oster.");

        public static readonly Vinstil KraftigRod = new Vinstil
        {
            navn = "Kraftig rødvin", smak = "Mørke bær, krydder og fast garvestoff, ofte med preg av eik.", temperatur = "16–18 °C",
            hverdag = "Burger, grillmat og kraftige gryter.", spesielt = "Entrecôte, lammestek og hjortefilet.",
            servering = "Dekanter unge viner i omtrent en time. Gamle viner helles forsiktig av bunnfallet rett før servering.", fraAr = 3, tilAr = 12
        }.Til(Matrett.Biff, 3, "Fett og protein i kjøttet mykner garvestoffet, og vinen tåler stekeskorpe og saus.")
         .Til(Matrett.Lam, 3, "Kraften i vinen svarer til den tydelige smaken av lam.")
         .Til(Matrett.Vilt, 3, "Mørk frukt og krydder kler hjort, elg og rein.")
         .Til(Matrett.Pasta, 2, "Best til kraftig kjøttragu.")
         .Til(Matrett.Ost, 2, "Velg harde, lagrede oster. Myke oster kan gjøre vinen bitter.");

        public static readonly Vinstil StramRod = new Vinstil
        {
            navn = "Stram, lagringsverdig rødvin", smak = "Kirsebær, roser og tjære, med høy syre og mye garvestoff.", temperatur = "16–18 °C",
            hverdag = "Sopprisotto og langtidskokte gryter.", spesielt = "Vilt, oksestek og retter med trøffel.",
            servering = "Dekanter unge viner i en til to timer. Gamle viner helles forsiktig av bunnfallet.", fraAr = 5, tilAr = 20
        }.Til(Matrett.Vilt, 3, "Syre og garvestoff står imot kraftig vilt, sopp og fløtesaus.")
         .Til(Matrett.Biff, 3, "Trenger kjøtt med fett, og gir friskhet tilbake.")
         .Til(Matrett.Lam, 2, "God til langtidsstekt lam.")
         .Til(Matrett.Pasta, 2, "Best med sopp, trøffel eller kjøttragu.")
         .Til(Matrett.Ost, 2, "Velg lagrede, harde oster som parmesan.");

        public static readonly Vinstil FriskHvit = new Vinstil
        {
            navn = "Frisk hvitvin", smak = "Sitrus, grønt eple og høy syre, som oftest uten eik.", temperatur = "8–10 °C",
            hverdag = "Fiskekaker, reker og salater.", spesielt = "Østers, kamskjell og kveite.",
            servering = "Rett fra kjøleskapet. Trenger ikke dekantering.", fraAr = 1, tilAr = 5
        }.Til(Matrett.Fisk, 3, "Syren virker som en skvis sitron, og passer særlig til skalldyr og hvit fisk.")
         .Til(Matrett.Ost, 2, "Svært god til geitost og ferske oster.")
         .Til(Matrett.Pasta, 2, "Fin til pasta med sjømat, sitron eller urter.");

        public static readonly Vinstil FyldigHvit = new Vinstil
        {
            navn = "Fyldig hvitvin", smak = "Moden frukt og rund kropp, ofte med smør og vanilje fra eik.", temperatur = "10–12 °C",
            hverdag = "Kylling, fiskegrateng og kremet pasta.", spesielt = "Hummer, piggvar og kveite i smørsaus.",
            servering = "Ta den ut av kjøleskapet et kvarter før servering.", fraAr = 2, tilAr = 7
        }.Til(Matrett.Fisk, 3, "Kroppen holder følge med laks, hummer og fisk i smørsaus.")
         .Til(Matrett.Pasta, 2, "God til fløtesaus, carbonara og sopp.")
         .Til(Matrett.Ost, 2, "Velg hvitmuggost eller faste, nøtteaktige oster.");

        public static readonly Vinstil AromatiskHvit = new Vinstil
        {
            navn = "Aromatisk hvitvin", smak = "Blomster, krydder og moden frukt, iblant med litt sødme.", temperatur = "8–10 °C",
            hverdag = "Asiatisk mat og krydret kylling.", spesielt = "Skalldyr med chili og ingefær, og modne kittoster.",
            servering = "Godt avkjølt. Trenger ikke dekantering.", fraAr = 1, tilAr = 5
        }.Til(Matrett.Ost, 3, "Aromaene står imot kraftige kittoster og blåmuggost.")
         .Til(Matrett.Fisk, 2, "Best til krydret fisk og skalldyr.");

        public static readonly Vinstil Hvit = new Vinstil
        {
            navn = "Hvitvin", smak = "Varierer fra lett og frisk til fyldig. Registrer drue for et mer presist svar.", temperatur = "8–12 °C",
            hverdag = "Fisk, kylling og salater.", spesielt = "Skalldyr og kveite.",
            servering = "De friske serveres kaldest, de fyldige litt varmere.", fraAr = 1, tilAr = 5
        }.Til(Matrett.Fisk, 3, "Hvitvin er det trygge valget til fisk og skalldyr.")
         .Til(Matrett.Ost, 2, "Passer til de fleste ferske og myke oster.")
         .Til(Matrett.Pasta, 2, "Fin til pasta med sjømat eller fløtesaus.");

        public static readonly Vinstil Rod = new Vinstil
        {
            navn = "Rødvin", smak = "Varierer fra lett og bærpreget til kraftig. Registrer drue for et mer presist svar.", temperatur = "15–18 °C",
            hverdag = "Pasta med kjøttsaus, pizza og gryter.", spesielt = "Stek av storfe eller lam.",
            servering = "Smak først. Virker den stram, kan den ha godt av en stund i karaffel.", fraAr = 2, tilAr = 8
        }.Til(Matrett.Biff, 2, "Rødvin passer som regel godt til storfekjøtt.")
         .Til(Matrett.Lam, 2, "Rødvin passer som regel godt til lam.")
         .Til(Matrett.Vilt, 2, "Rødvin passer som regel godt til vilt.")
         .Til(Matrett.Pasta, 2, "Best til pasta med kjøtt eller tomat.")
         .Til(Matrett.Ost, 2, "Faste oster er tryggest.");

        public static readonly Vinstil Rose = new Vinstil
        {
            navn = "Rosévin", smak = "Jordbær, bringebær og sitrus, som oftest tørr og frisk.", temperatur = "8–10 °C",
            hverdag = "Salater, grillet kylling og pizza.", spesielt = "Grillet laks, skalldyr og spekemat.",
            servering = "Godt avkjølt. Trenger ikke dekantering.", fraAr = 0, tilAr = 3
        }.Til(Matrett.Fisk, 2, "Særlig god til laks, ørret og grillede skalldyr.")
         .Til(Matrett.Pasta, 2, "Frisk nok til tomat, og lett nok til grønnsaker og sjømat.")
         .Til(Matrett.Ost, 2, "Fin til ferske oster og geitost.");

        public static readonly Vinstil Musserende = new Vinstil
        {
            navn = "Tørr musserende vin", smak = "Eple, sitrus og bobler, ofte med preg av brød eller nøtter.", temperatur = "6–8 °C",
            hverdag = "Snacks, sushi og stekt mat med salt.", spesielt = "Aperitiff, østers og andre skalldyr.",
            servering = "Avkjøl godt og åpne forsiktig. Skal ikke dekanteres.",
            lagring = "Varierer mye. De fleste er klare til å drikkes når de selges, mens årgangschampagne kan lagres lenge."
        }.Til(Matrett.Fisk, 3, "Syre, bobler og salt fra havet passer svært godt sammen.")
         .Til(Matrett.Ost, 2, "Boblene friskner opp mellom bitene, særlig til kremete oster.");

        public static readonly Vinstil SotMusserende = new Vinstil
        {
            navn = "Søt musserende vin", smak = "Druer, fersken og blomster, med tydelig sødme.", temperatur = "6–8 °C",
            hverdag = "Frukt og kaker.", spesielt = "Bærdesserter og marengs.",
            servering = "Avkjøl godt og åpne forsiktig. Skal ikke dekanteres.", lagring = "Best som ung og frisk."
        }.Til(Matrett.Dessert, 3, "Lett sødme og bobler passer til frukt, bær og luftige kaker.");

        public static readonly Vinstil Dessertvin = new Vinstil
        {
            navn = "Dessertvin", smak = "Honning, aprikos og tørket frukt, med tydelig sødme.", temperatur = "8–10 °C",
            hverdag = "Eplekake og fruktdesserter.", spesielt = "Crème brûlée, blåmuggost og gåselever.",
            servering = "Serveres i små glass. Vinen bør være minst like søt som desserten.",
            lagring = "Varierer mye. Sødme og syre gjør at mange tåler lang lagring."
        }.Til(Matrett.Dessert, 3, "Sødmen i vinen holder følge med desserten.")
         .Til(Matrett.Ost, 3, "Sødme mot salt blåmuggost passer svært godt sammen.");

        public static readonly Vinstil Sterkvin = new Vinstil
        {
            navn = "Sterkvin", smak = "Kraftig og varm. Portvin og madeira er ofte søte, mens mange sherryer er tørre.", temperatur = "12–16 °C, tørr sherry 7–10 °C",
            hverdag = "Nøtter og et stykke sjokolade.", spesielt = "Blåmuggost, sjokoladedessert og julekaker.",
            servering = "Serveres i små glass. Årgangsportvin har bunnfall og bør dekanteres.",
            lagring = "Varierer mye mellom typene. Årgangsportvin kan lagres i flere tiår, mens tørr, lys sherry bør drikkes ung."
        }.Til(Matrett.Dessert, 3, "Søt portvin og madeira tåler sjokolade, nøtter og karamell. Gjelder ikke tørr sherry.")
         .Til(Matrett.Ost, 3, "Portvin og blåmuggost er en klassisk kombinasjon.");

        public static readonly Vinstil Oransjevin = new Vinstil
        {
            navn = "Oransjevin", smak = "Tørket frukt, te og nøtter, med litt garvestoff fra drueskallene.", temperatur = "12–14 °C",
            hverdag = "Krydrede grønnsaksretter og spekemat.", spesielt = "Modne oster og retter med mye umami.",
            servering = "Ikke for kald. Unge viner kan ha godt av litt luft.", fraAr = 1, tilAr = 6
        }.Til(Matrett.Ost, 3, "Garvestoff og nøttepreg kler faste, modne oster.")
         .Til(Matrett.Fisk, 2, "Best til kraftig og krydret fisk.")
         .Til(Matrett.Pasta, 2, "God til sopp og grønnsaker.");

        public static readonly Vinstil[] Alle =
        {
            LettRod, MiddelsRod, KraftigRod, StramRod, Rod, FriskHvit, FyldigHvit, AromatiskHvit, Hvit,
            Rose, Musserende, SotMusserende, Dessertvin, Sterkvin, Oransjevin
        };

        // Skrives slik Sok.Normaliser gjør dem: små bokstaver uten aksenter
        static readonly (Vinstil stil, string[] druer)[] Rode =
        {
            (LettRod, new[] { "pinot noir", "spatburgunder", "pinot nero", "gamay", "schiava", "trollinger", "frappato", "cinsault", "zweigelt", "poulsard" }),
            (MiddelsRod, new[] { "sangiovese", "tempranillo", "tinto fino", "merlot", "barbera", "grenache", "garnacha", "cannonau", "cabernet franc", "corvina", "dolcetto", "blaufrankisch", "carmenere", "mencia", "nerello mascalese", "montepulciano", "nero d avola", "nero davola" }),
            (KraftigRod, new[] { "cabernet sauvignon", "syrah", "shiraz", "malbec", "mourvedre", "monastrell", "mataro", "primitivo", "zinfandel", "petit verdot", "petite sirah", "touriga nacional", "tannat", "pinotage", "negroamaro", "aglianico", "carignan", "carinena" }),
            (StramRod, new[] { "nebbiolo", "spanna", "chiavennasca" }),
        };

        static readonly (Vinstil stil, string[] druer)[] Hvite =
        {
            (FriskHvit, new[] { "sauvignon blanc", "riesling", "albarino", "alvarinho", "gruner veltliner", "pinot grigio", "melon de bourgogne", "muscadet", "vermentino", "verdejo", "assyrtiko", "picpoul", "chenin blanc", "silvaner", "sylvaner", "aligote", "cortese", "garganega", "arneis", "pinot blanc", "pinot bianco", "weissburgunder", "pigato" }),
            (FyldigHvit, new[] { "chardonnay", "viognier", "semillon", "marsanne", "roussanne", "grenache blanc", "garnacha blanca", "fiano", "pinot gris", "grauburgunder", "godello", "encruzado" }),
            (AromatiskHvit, new[] { "gewurztraminer", "traminer", "muscat", "moscato", "muskateller", "torrontes", "scheurebe", "moschofilero" }),
        };

        // Brukes bare når ingen kjent drue er registrert. Det mest bestemte står først.
        static readonly (Vinstil stil, string[] steder)[] RodeSteder =
        {
            (StramRod, new[] { "barolo", "barbaresco", "langhe nebbiolo", "gattinara", "ghemme" }),
            (KraftigRod, new[] { "amarone", "bordeaux", "medoc", "haut medoc", "margaux", "pauillac", "saint julien", "st julien", "saint estephe", "st estephe", "pessac leognan", "hermitage", "crozes hermitage", "cote rotie", "cornas", "saint joseph", "chateauneuf du pape", "gigondas", "bandol", "priorat", "douro", "barossa", "napa valley", "napa", "cahors", "madiran" }),
            (MiddelsRod, new[] { "saint emilion", "st emilion", "pomerol", "chianti", "brunello di montalcino", "rosso di montalcino", "brunello", "montalcino", "rioja", "ribera del duero", "cotes du rhone", "valpolicella", "toscana", "etna", "chinon", "bierzo" }),
            (LettRod, new[] { "beaujolais", "morgon", "fleurie", "moulin a vent", "brouilly", "bourgogne", "burgund", "burgundy", "gevrey chambertin", "nuits saint georges", "pommard", "volnay", "beaune" }),
        };

        static readonly (Vinstil stil, string[] steder)[] HviteSteder =
        {
            (FriskHvit, new[] { "chablis", "petit chablis", "sancerre", "pouilly fume", "muscadet", "mosel", "rheingau", "nahe", "wachau", "kamptal", "rias baixas", "vinho verde", "gavi", "soave", "marlborough", "rueda", "santorini" }),
            (FyldigHvit, new[] { "meursault", "puligny montrachet", "chassagne montrachet", "montrachet", "pouilly fuisse", "macon", "bourgogne", "burgund", "burgundy", "condrieu" }),
        };

        static readonly string[] SoteBobler = { "asti", "moscato", "brachetto", "demi sec", "doux", "dolce" };

        /// <summary>Null når typen ikke er registrert.</summary>
        public static Vinstil Stil(Vin v)
        {
            switch (v.type)
            {
                case Vintype.Rodvin: return Finn(v, Rode, RodeSteder) ?? Rod;
                case Vintype.Hvitvin: return Finn(v, Hvite, HviteSteder) ?? Hvit;
                case Vintype.Rose: return Rose;
                case Vintype.Musserende:
                    return SoteBobler.Any(s => Har($"{v.navn} {v.region} {string.Join(" ", v.druer)}", s)) ? SotMusserende : Musserende;
                case Vintype.Dessertvin: return Dessertvin;
                case Vintype.Sterkvin: return Sterkvin;
                case Vintype.Oransjevin: return Oransjevin;
                default: return null;
            }
        }

        static Vinstil Finn(Vin v, (Vinstil stil, string[] druer)[] druer, (Vinstil stil, string[] steder)[] steder)
        {
            // Det familien har fylt ut, går foran det som er slått opp
            Vinopplysning o = Vinopplysninger.Finn(v);
            foreach (string d in v.druer.Count > 0 || o == null ? v.druer : o.Drueliste)
                foreach (var g in druer)
                    if (g.druer.Any(x => Har(d, x))) return g.stil;
            foreach (string tekst in new[] { v.region, v.navn })
            {
                foreach (var g in steder)
                    if (g.steder.Any(x => Har(tekst, x))) return g.stil;
                foreach (var g in druer)
                    if (g.druer.Any(x => Har(tekst, x))) return g.stil;
            }
            return null;
        }

        /// <summary>Bare hele ord teller, så «Mâconnais» ikke blir «Mâcon».</summary>
        static bool Har(string tekst, string ord) => $" {Sok.Normaliser(tekst)} ".Contains($" {ord} ");

        /// <summary>Vinene på hytta som passer, de beste først.</summary>
        public static List<Matforslag> TilRett(Vinsamling samling, Matrett rett) =>
            samling.Finn(new Vinfilter())
                .Select(v => (vin: v, stil: Stil(v)))
                .Where(x => x.stil != null)
                .Select(x => Forslag(x.vin, x.stil, rett))
                .Where(f => f.match != null)
                .OrderByDescending(f => f.match.poeng)          // OrderBy beholder rekkefølgen på navn for like
                .ToList();

        /// <summary>Det kildene anbefaler for akkurat denne vinen, går foran det som er vanlig for stilen.</summary>
        static Matforslag Forslag(Vin v, Vinstil s, Matrett rett)
        {
            Vinopplysning o = Vinopplysninger.Finn(v);
            Matmatch m = o != null && o.retter.Contains(rett)
                ? new Matmatch { rett = rett, poeng = 3, hvorfor = $"Anbefalt til denne vinen: {char.ToLowerInvariant(o.passerTil[0])}{o.passerTil.Substring(1)}." }
                : s.mat.Find(x => x.rett == rett);
            return new Matforslag { vin = v, stil = s, match = m, temperatur = string.IsNullOrEmpty(o?.serveres) ? s.temperatur : o.serveres };
        }

        /// <summary>Vanlig lagring for stilen, regnet om til årstall når årgangen er kjent.</summary>
        public static string Lagring(Vin v, Vinstil s, int iAr)
        {
            if (s.tilAr == 0) return s.lagring;
            string vindu = s.fraAr == 0 ? $"Best innen {s.tilAr} år" : $"Vanligvis best {s.fraAr}–{s.tilAr} år etter årgangen";
            if (v.argang == 0) return vindu + ".";
            int fra = v.argang + s.fraAr, til = v.argang + s.tilAr;
            string na = iAr < fra ? "Den kan gjerne ligge litt til." : iAr > til ? "Den er eldre enn det, så smak på den før servering." : "Nå er en god tid å åpne den.";
            return $"{vindu}, altså omtrent {fra}–{til}. {na}";
        }

        public static string Navn(Matrett r) => r == Matrett.Fisk ? "Fisk og sjømat" : r.ToString();
    }
}
