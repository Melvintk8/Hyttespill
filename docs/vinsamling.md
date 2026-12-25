# Vinsamlingen

Valgt 2026-12-24: Firebase Firestore, én innlogging per person, alle kan endre. Ingen frakoblet modus.

## Rekkefølge
1. **Kjerne med regler og tester, lagret lokalt (bygget 2026-12-24)**
2. **Firestore og innlogging (bygget 2026-12-24, lagring bekreftet med en ekte bruker samme dag)**
3. **Flasker i skapene som kan plukkes opp og flyttes (bygget 2026-12-24)**
4. **Menyen med søk, detaljer og «Legg til vin» (bygget 2026-12-24)**
5. **Matmatching, med smaksprofil, serveringstemperatur og lagringspotensial i detaljvinduet (bygget 2026-12-24)**

## Slik henger det sammen
Koden ligger i `Assets/Skript/Vinsamling`, navnerom `Hytte.Kjeller`. Skriptene under «I spillet» bruker den.

| Fil | Ansvar |
|---|---|
| `Vinsamling.cs` | Den ene kilden for både skap og meny. Alle endringer går hit, og `Endret` varsler når noe er lagret |
| `Modell.cs` | Vin, flaske og hendelse |
| `Plassregister.cs` | De 129 plassene, naboer og lag |
| `Lager.cs` | `IVinlager`, som begge lagringsmåtene oppfyller, og reglene som alltid gjelder |
| `FirestoreVinlager.cs` | Den delte samlingen i Firestore |
| `FirebaseInnlogging.cs` | Innlogging, og fornying av den |
| `Bildelager.cs` | Flaskebildene, i Firestore eller i en mappe for prøvevinene |
| `Nett.cs` | Nettforespørsler, og oppsettet fra `firebase.json` |
| `FilVinlager.cs` | Lagring i en fil på maskinen. Brukes av prøvevinene |
| `Sikkerhetskopi.cs` | JSON som kan leses inn igjen, og CSV til regneark |
| `Vinkunnskap.cs` | Generell kunnskap om 15 vinstiler: smak, servering, lagring og mat |
| `Vinopplysninger.cs` | Det kildene sier om hver enkelt vin: druer, område, smak, mat, servering, drikkevindu og lenke til kilden |
| `Sok.cs` | Søk, filter og sortering |

## I spillet
Komponentene legges på og kobles av Hytte > Bygg loftstua på nytt.

| Skript i `Assets/Skript` | Ligger på | Ansvar |
|---|---|---|
| `Vinkjeller.cs` | Vinkjeller | Holder samlingen som alt i scenen deler |
| `Vinskap.cs` | Begge vinskapene | Viser flaskene på plassene sine, og finner plassen det siktes på |
| `Hand.cs` | Spiller | Åpner skap, tar, flytter og tar ut flasker |
| `Hender.cs` | Spiller | Viser hendene: svinger når du går, strekker seg mot dører og hyller, og holder flasken |
| `Innloggingsvindu.cs` | Skjerm | Innlogging, glemt passord og navn. Spilleren står stille til det er lukket |
| `Meny/Vinmeny.cs` | Skjerm | Menyen «Vinsamling». Bygger sidene når spillet starter. I Inspector: Kjeller, Spiller og Hand |
| `Flaskevisning.cs` | Flaskeprefaben | Kapselfarge etter vintype, og bredere form for brede flasker |

- Spillet spør etter innlogging. «Se deg rundt med prøveviner» bruker oppdiktede viner i `vinsamling_prove.json`, og rører aldri den ekte samlingen. **Prøvesamling** på Vinkjeller hopper rett til prøvevinene.
- Hytte > Legg innlogging og vinmeny i scenen bygger bare disse på nytt, uten å røre lyset.
- Hytte > Legg hendene i scenen bygger bare hendene på nytt. Modellen kommer fra `Blender/scripts/build_hender.py`. Stilling og sving justeres på Hender i Inspector.
- En flaske i hånden står fortsatt på den gamle plassen i samlingen til den er satt inn eller tatt ut.
- Kapselfarger: rød, hvit, rosa og gull for rødvin, hvitvin, rosé og musserende, ellers sort. Fargene viser typen, ikke hvordan den ekte flasken ser ut.

## Som egen app
Hytte > Lag spillet som Mac-app lager `Build/Hyttespill.app`, som kan flyttes til Programmer. Må lages på nytt når noe i spillet er endret. Virker på Mac-er med Apple-brikke. Build-mappen er utenfor git, og appen inneholder oppsettet fra `firebase.json`.

## Som nettside
Hytte > Lag spillet som nettside lager `Build/Nettside`. Den virker på PC, Mac og telefon med samme lenke, brukere og vinsamling. Rundt 36 MB lastes første gang.

- **Telefon og nettbrett:** `Beroring.cs` lager styrespak og knapper, og menyen bygges for en liten skjerm. Spillet vises på tvers. Legg til `?mobil` i adressen for å prøve det på en PC.
- **Bildevalg og nedlasting:** `Nettleser.cs` og `Plugins/WebGL/Nettleser.jslib`.
- **Siden rundt spillet:** `WebGLTemplates/Hytte/index.html`.
- **Hosting:** `firebase.json` i rotmappen er oppsettet for Firebase Hosting. Den må ikke forveksles med `Assets/Resources/firebase.json`, som er spillets egen kobling til databasen.
- **Køer:** bruk `Ko.cs`, ikke `SemaphoreSlim`, `Task.Run` eller `Task.Delay`. De trenger bakgrunnstråder, som ikke finnes i nettleseren.
- Ctrl bøyer ikke spilleren på nettsiden, for Ctrl + W lukker fanen. Bruk C.

## Menyen
Åpnes med M eller knappen øverst til høyre. Esc går ett steg tilbake. Spilleren står stille mens den er åpen.

| Fil i `Assets/Skript/Meny` | Side |
|---|---|
| `Vinoversikt.cs` | Listen, med søk, filtre og sortering |
| `Vindetaljer.cs` | Én vin med flasker, uttatte flasker og historikk. Her ligger også siste hendelser, og skjemaet for kjøpsdato, pris og notater på én flaske |
| `Vinmat.cs` | Velg en matrett, og få forslag blant vinene på hytta |
| `Vinskjema.cs` | Ny vin, flere flasker og redigering |
| `Plassvelger.cs` | Begge skapene sett forfra |
| `Infokort.cs` | Ikke en side, men kortet som vises med I når du holder en flaske: mat, servering, lagring og egne notater. `Hand.cs` lager det når spillet kjører, så ingenting skal kobles i Inspector |
| `Bilder.cs` | Velger og krymper bilder, og husker dem som er hentet |
| `Ui.cs` | Farger, størrelser, knapper og felt |

- Bilder krympes til høyst 900 × 1200 og lagres før vinen som viser til dem. Bilder kan velges på Mac og Windows, ikke på iPhone ennå. HEIC virker bare på Mac.
- Sikkerhetskopien havner i `Dokumenter/Vinsamling`. Flaskebildene er ikke med.

### Skapene
Det er to like skap med 96 plasser hver. Samsung-skapet ble fjernet 25.12.2026.

| Skap | Plass i rommet | Id | Vintyper |
|---|---|---|---|
| Rødvinsskapet | Til venstre for døra | `rodvin_1_foran_1` | Bare rødvin |
| Hvitvinsskapet | Til høyre for døra | `svart_1_foran_1` | Alt annet, også musserende, rosé, sterkvin og ukjent type |

- `Vinsamling` avviser en plass i feil skap, så menyen, importen og rommet følger samme regel.
- Flasker i feil skap, eller i Samsung-skapet, står i `FeilPlassert`. Menyen spør om de skal flyttes, og `RyddSkapeneAsync` gjør det. Det samme skjer når en vin får ny vintype.
- `samsung_`-plassene finnes fortsatt i `Plassregister.Finn`, for historikken og for flasker som ikke er flyttet ennå.
- Utgaver av spillet fra før skapbyttet kjenner ikke `rodvin_`-plassene, og kan ikke lagre når de er tatt i bruk. Alle må ha den nye utgaven.

### Liste fra Vivino
**Mer → Hent liste fra Vivino** leser kjellerlisten som Vivino eksporterer (XLSX eller CSV). Siden viser hva som blir lagt til før noe lagres.

- Samme vin og årgang blir én vin med flere flasker. Bare flasker som mangler, legges til, så listen kan hentes flere ganger.
- Rødvin havner i rødvinsskapet, og alt annet i hvitvinsskapet. Er skapet fullt, registreres flaskene uten fast plass.
- Datoen i listen er når flasken ble lagt inn i Vivino, ikke når den ble kjøpt, så den tas ikke med. Region og drue finnes ikke i listen.
- Uvanlig flaskestørrelse og notater havner i notatet på flasken. Priser i andre valutaer enn NOK blir også et notat.
- Vivino skriver é, å og lignende feil i filen. Det rettes når listen leses.

### Flaskebilder fra en fil
**Mer → Hent flaskebilder** leser en zip-fil med JPEG-bilder (høyst 699 kB hver) og `bilder.json`, en liste med `produsent`, `navn`, `argang` (0 uten årgang) og `fil`. Bildet havner på vinen med samme navn og årgang.

- Viner som har bilde fra før, beholder det, så filen kan hentes flere ganger.
- Pakken med familiens flasker er privat og ligger ikke i git. Bildene er hentet fra produsentenes egne nettsider, og er bare til bruk i samlingen, bak innlogging.

## Matmatching
- Stilen finnes ut fra vintype og drue. Den første drua i listen teller mest. Mangler en kjent drue, brukes region og navn, ellers generelle råd for typen.
- Uten vintype gis ingen råd. Matsiden sier fra om hvor mange viner det gjelder.
- Alt i `Vinkunnskap.cs` er generelle råd, ikke opplysninger om en bestemt flaske. De lagres ikke i databasen. Nye druer og regioner legges til i listene der, med små bokstaver uten aksenter.
- `Vinopplysninger.cs` går foran `Vinkunnskap.cs`. Generelle råd vises bare for felt kildene ikke dekker, og er merket. Det familien har fylt ut selv, går foran begge.
- En vin finnes når alle ordene i `nokkel` står i produsent og navn, og typen stemmer. Er årgangen en annen, vises et forbehold, og drikkevinduet utelates.
- Nye viner er ikke slått opp. Legg til en `Vinopplysning` med kilde for å gi dem egne opplysninger. Felt uten dekning i en kilde skal stå tomme. `EkteListeHarOpplysninger` sjekker mot Vivino-listen når `HYTTE_VIVINO` er satt.
- Opplysningene følger med spillet, og lagres ikke i databasen.
- Nettsiden bruker skriften `Assets/Skrift/Resources/Nettskrift.ttf` (Liberation Sans, åpen lisens), fordi Unitys innebygde skrift mangler tegn som tankestrek der.
- Kunnskapen ligger i kode og ikke i ScriptableObjects, så reglene kan testes uten en scene.

## Firebase
- Prosjekt `hytteprosjekt-b735b`, Firestore i `eur3`, gratisplanen. Selvregistrering er slått av, så nye brukere legges til under Authentication > Users.
- `Assets/Resources/firebase.json` har `prosjektId` og `apiNokkel`. Den er utenfor git, og må kopieres til nye maskiner som skal bygge spillet.
- Tilgangsreglene ligger i `Firebase/firestore.rules`. Endres filen, må den også publiseres i Firebase-konsollen.
- `bilder` har ett dokument per flaskebilde. Et nytt bilde får ny id, så de gamle endres aldri.
- Samlingene `viner`, `flasker` og `hendelser` har ett dokument per ting. `samling/tilstand` har løpenummeret `rev`, som øker med én per lagring. Alt som lagres samtidig får samme `rev`.
- Spillet leser løpenummeret hvert tiende sekund, og henter bare det som er nyere. En lagring går bare gjennom hvis ingen andre har lagret siden sist. Ellers hentes endringene deres, og lagringen prøves på nytt oppå dem.
- Ingenting kan slettes fra spillet, og historikken kan bare vokse.
- Passordet lagres ikke. `innlogging.json` i spillets datamappe holder brukeren innlogget.

## Regler
- Mange flasker lagres åtte om gangen. Stopper det underveis, beholdes de som er lagret, og menyen sier hvor mange som mangler.
- Antall er alltid antall flasker som er på hytta. Det lagres ikke som eget tall.
- En flaske kan stå på hytta uten plass i et skap.
- En bred flaske tar to naboplasser i samme lag.
- Øvre lag kan bare brukes når laget under er fullt. Flasker under kan likevel tas ut, så historikken ikke stopper noen.
- Uttatte flasker slettes ikke. De får status drukket eller fjernet, og kan settes tilbake.
- Samme navn og årgang gir varsel om duplikat, med mindre begge har ulik produsent.
- Har noen andre endret det samme i mellomtiden, avvises endringen og samlingen hentes på nytt.
- En sikkerhetskopi kan bare leses inn i en tom samling.

Testene kjøres i Unity under Window > General > Test Runner, fanen EditMode.
