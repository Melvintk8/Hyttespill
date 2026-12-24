using System;
using System.Collections.Generic;

namespace Hytte.Kjeller
{
    // Tallene lagres i databasen. Legg nye verdier til på slutten, og endre aldri de som finnes.
    public enum Vintype { Ukjent = 0, Rodvin = 1, Hvitvin = 2, Rose = 3, Musserende = 4, Dessertvin = 5, Sterkvin = 6, Oransjevin = 7 }

    public enum Flaskestatus { PaHytta = 0, Drukket = 1, Fjernet = 2 }

    public enum Hendelsestype { VinRegistrert = 0, VinRedigert = 1, FlaskeLagtTil = 2, FlaskeFlyttet = 3, FlaskeTattUt = 4, FlaskeSattTilbake = 5, FlaskeRedigert = 6 }

    /// <summary>Opplysninger som er felles for alle flasker av samme vin og årgang.</summary>
    [Serializable]
    public class Vin
    {
        public string id = "";
        public int versjon;
        public string navn = "";
        public string produsent = "";
        /// <summary>0 betyr uten årgang eller ukjent.</summary>
        public int argang;
        public string land = "";
        public string region = "";
        public List<string> druer = new List<string>();
        public Vintype type;
        /// <summary>Id til bildet i IBildelager. Tom uten bilde.</summary>
        public string bilde = "";
        public string notater = "";
    }

    /// <summary>Én fysisk flaske. Antallet av en vin er alltid antall flasker, og lagres aldri som et eget tall.</summary>
    [Serializable]
    public class Flaske
    {
        public const int UkjentPris = -1;

        public string id = "";
        public int versjon;
        public string vinId = "";
        public Flaskestatus status;
        /// <summary>For eksempel svart_1_foran_3. Tom når flasken er på hytta uten fast plass, eller er tatt ut.</summary>
        public string plass = "";
        /// <summary>Naboplassen en bred flaske også opptar. Ellers tom.</summary>
        public string ekstraPlass = "";
        /// <summary>åååå-MM-dd, eller tom når datoen er ukjent.</summary>
        public string kjopsdato = "";
        public int prisOre = UkjentPris;
        public string notater = "";
    }

    [Serializable]
    public class Hendelse
    {
        public string id = "";
        /// <summary>UTC, ISO 8601.</summary>
        public string tid = "";
        public string hvem = "";
        public Hendelsestype type;
        public string vinId = "";
        public string flaskeId = "";
        public string fraPlass = "";
        public string tilPlass = "";
        public string notat = "";
    }

    [Serializable]
    public class Samlingsdata
    {
        public const int GjeldendeFormat = 1;

        public int format = GjeldendeFormat;
        public List<Vin> viner = new List<Vin>();
        public List<Flaske> flasker = new List<Flaske>();
        public List<Hendelse> hendelser = new List<Hendelse>();
    }

    /// <summary>
    /// Alt som skal lagres samlet, enten alt eller ingenting. Viner og flasker har versjonen de hadde
    /// da de ble lest (0 for nye). Lageret avviser hele settet hvis noen andre har endret dem siden.
    /// </summary>
    public class Endringssett
    {
        public readonly List<Vin> viner = new List<Vin>();
        public readonly List<Flaske> flasker = new List<Flaske>();
        public readonly List<Hendelse> hendelser = new List<Hendelse>();
    }
}
