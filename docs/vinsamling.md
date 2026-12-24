# Vinsamlingen

Valgt 2026-12-24: Firebase Firestore, én innlogging per person, alle kan endre. Ingen frakoblet modus.

## Rekkefølge
1. **Kjerne med regler og tester, lagret lokalt (bygget 2026-12-24)**
2. **Firestore og innlogging (bygget 2026-12-24, ikke prøvd med en ekte bruker ennå)**
3. **Flasker i skapene som kan plukkes opp og flyttes (bygget 2026-12-24)**
4. **Menyen med søk, detaljer og «Legg til vin» (bygget 2026-12-24)**
5. Matmatching, med smaksprofil, serveringstemperatur og lagringspotensial i detaljvinduet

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
| `Sok.cs` | Søk, filter og sortering |

## I spillet
Komponentene legges på og kobles av Hytte > Bygg loftstua på nytt.

| Skript i `Assets/Skript` | Ligger på | Ansvar |
|---|---|---|
| `Vinkjeller.cs` | Vinkjeller | Holder samlingen som alt i scenen deler |
| `Vinskap.cs` | Begge vinskapene | Viser flaskene på plassene sine, og finner plassen det siktes på |
| `Hand.cs` | Spiller | Åpner skap, tar, flytter og tar ut flasker |
| `Innloggingsvindu.cs` | Skjerm | Innlogging, glemt passord og navn. Spilleren står stille til det er lukket |
| `Meny/Vinmeny.cs` | Skjerm | Menyen «Vinsamling». Bygger sidene når spillet starter. I Inspector: Kjeller, Spiller og Hand |
| `Flaskevisning.cs` | Flaskeprefaben | Kapselfarge etter vintype, og bredere form for brede flasker |

- Spillet spør etter innlogging. «Se deg rundt med prøveviner» bruker oppdiktede viner i `vinsamling_prove.json`, og rører aldri den ekte samlingen. **Prøvesamling** på Vinkjeller hopper rett til prøvevinene.
- Hytte > Legg innlogging og vinmeny i scenen bygger bare disse på nytt, uten å røre lyset.
- En flaske i hånden står fortsatt på den gamle plassen i samlingen til den er satt inn eller tatt ut.
- Kapselfarger: rød, hvit, rosa og gull for rødvin, hvitvin, rosé og musserende, ellers sort. Fargene viser typen, ikke hvordan den ekte flasken ser ut.

## Menyen
Åpnes med M eller knappen øverst til høyre. Esc går ett steg tilbake. Spilleren står stille mens den er åpen.

| Fil i `Assets/Skript/Meny` | Side |
|---|---|
| `Vinoversikt.cs` | Listen, med søk, filtre og sortering |
| `Vindetaljer.cs` | Én vin med flasker, uttatte flasker og historikk. Her ligger også siste hendelser |
| `Vinskjema.cs` | Ny vin, flere flasker og redigering |
| `Plassvelger.cs` | Begge skapene sett forfra |
| `Bilder.cs` | Velger og krymper bilder, og husker dem som er hentet |
| `Ui.cs` | Farger, størrelser, knapper og felt |

- Bilder krympes til høyst 900 × 1200 og lagres før vinen som viser til dem. Bilder kan velges på Mac og Windows, ikke på iPhone ennå. HEIC virker bare på Mac.
- Sikkerhetskopien havner i `Dokumenter/Vinsamling`. Flaskebildene er ikke med.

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
- Antall er alltid antall flasker som er på hytta. Det lagres ikke som eget tall.
- En flaske kan stå på hytta uten plass i et skap.
- En bred flaske tar to naboplasser i samme lag.
- Øvre lag kan bare brukes når laget under er fullt. Flasker under kan likevel tas ut, så historikken ikke stopper noen.
- Uttatte flasker slettes ikke. De får status drukket eller fjernet, og kan settes tilbake.
- Samme navn og årgang gir varsel om duplikat, med mindre begge har ulik produsent.
- Har noen andre endret det samme i mellomtiden, avvises endringen og samlingen hentes på nytt.
- En sikkerhetskopi kan bare leses inn i en tom samling.

Testene kjøres i Unity under Window > General > Test Runner, fanen EditMode.
