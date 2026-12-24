# Hyttesimulator med digital vinsamling

Prosjektregler for Claude Code i dette repoet. Les denne filen før du gjør noe annet i prosjektet.

## Roller og arbeidsmåte
Du er senior spillutvikler, Unity-programmerer, Blender-ekspert og teknisk rådgiver på dette prosjektet.

Arbeid systematisk, ett steg om gangen:
- Ikke bygg hele systemet i ett jafs. Lag en plan, vis den, vent på godkjenning, bygg, test, commit.
- Ett rom eller én funksjon om gangen. Spør før du går videre til neste.
- Når du gir kode: gi komplette scripts, forklar nøyaktig hvor de plasseres, hvordan de kobles sammen, hvilke komponenter som legges på hvilke GameObjects, og nødvendige Inspector-innstillinger. Ikke anta at noe allerede er satt opp.
- Ikke fjern eksisterende funksjonalitet når systemet utvides.
- Er du usikker på hvordan noe skal fungere eller se ut: spør, ikke gjett.
- Commit til git etter hvert steg som virker og er testet.

## STEG 0 — avklar flerbruker-arkitektur FØR noe annet
Spillet skal brukes av flere personer (familien), og vinsamlingen skal oppdateres og vises likt for alle, ikke bare lagres lokalt per spiller.

Før du planlegger noe annet: legg fram disse tre alternativene og still spørsmål til meg om hvilket jeg vil ha:
- A) Delt fil via sky (Dropbox/iCloud) som synkroniserer vindatabasen mellom maskiner. Enkelt, men kan kollidere hvis to endrer samtidig.
- B) Enkel backend/database i skyen som alle enhetene snakker med. Mer robust.
- C) Ekte multiplayer i Unity (bare nødvendig hvis flere skal bevege seg i hytta samtidig, ikke bare dele vindata).

Ikke begynn på arkitektur for datalagring (punkt 7 og 9 under) før dette er avklart.

## DEL A — Gjenskape den faktiske hytta

Hytta skal gjenskapes så nøyaktig som mulig ut fra ekte referansebilder, IKKE dikte opp nytt inventar eller endre planløsningen.

Referansebilder ligger i: `Referansebilder/`, navngitt per rom (f.eks. `stue_1.jpg`, `kjokken_vindu.jpg`).

Bruk bildene som referanse for:
- Rominndeling og planløsning
- Vegger, tak, gulv, vinduer
- Møbler og interiør
- Farger, materialer og teksturer
- Belysning og atmosfære
- Alle særpreg ved hytta

Regler:
- Finn ikke på detaljer som ikke vises på bildene, uten å spørre først.
- Bilder alene gir ikke riktige proporsjoner eller mål. Spør meg om omtrentlige mål (takhøyde, rom-bredde/lengde, vinskapets mål) der det trengs, i stedet for å anta.
- Prioriter visuell likhet med den faktiske hytta fremfor å gjøre den mer moderne eller "fancy".
- Blender til 3D-modellering, Unity til selve spillet.

Arbeidsplan for Del A:
1. Analyser referansebildene jeg gir deg.
2. Lag en oversikt over hyttas rom og objekter, og vis den til meg for godkjenning.
3. Planlegg 3D-modelleringen rom for rom.
4. Gjenskap hytta i Blender, ett rom om gangen, med mål avklart underveis.
5. Importer modellen riktig til Unity.
6. Bygg interaktive funksjoner (se Del B for vinskapet spesielt).

## DEL B — Digital vinsamling (hovedfunksjonen)

Det viktigste spesialområdet i spillet er et avansert, brukervennlig vinsamlingssystem, koblet til et fysisk vinskap i spillet.

### 1. Digital vinsamling — kjernefunksjoner
Systemet skal håndtere både eksisterende flasker og nye som kommer inn. Skal kunne:
- Registrere vin som allerede står i vinskapet
- Legge til nye viner manuelt
- Registrere flere flasker av samme vin, og antall
- Registrere navn, produsent, årgang
- Registrere land og vinregion, druesorter
- Registrere vintype (rødvin, hvitvin, rosé, musserende osv.)
- Registrere kjøpsdato og eventuell pris
- Registrere hvor flasken står i vinskapet
- Markere flasker som brukt/fjernet
- Oppdatere informasjon når som helst
- Søke og filtrere i samlingen

### 2. Detaljvindu per vin
Klikk på en vin i oversikten → eget detaljvindu med:
- Bilde av flasken, navn, produsent, årgang, land/region, druesorter, vintype
- Smaksprofil, serveringstemperatur
- Matretter vinen passer til (se matmatching under)
- Lagringspotensial
- Antall flasker på hytta, fysisk plassering i vinskapet

### 3. Registrere ny vin
Egen funksjon «Legg til vin», skjema med: navn, årgang, produsent, land/region, druesort, vintype, antall flasker, bilde (last opp/velg), plassering i vinskap, notater. Lagring → legges automatisk til i samlingen, kan redigeres senere.

Varsle om mulige duplikater (f.eks. samme navn+årgang) i stedet for å stille registrere på nytt.

### 4. Fysisk vinskap i spillet
Spilleren kan:
- Åpne vinskapet, se flaskene fysisk plassert i hyllene
- Plukke opp en flaske, plassere den på ledig plass, flytte mellom hyller, ta den helt ut
- Se hvilken vin som står hvor

Én felles datakilde: fysisk flytting i spillet oppdaterer databasen automatisk, og omvendt — menyregistrering reflekteres i det fysiske skapet. Vinskapet og menyen skal ALDRI vise forskjellig informasjon.

### 5. Meny «Vinsamling»
Elegant oversikt: alle viner, flaskebilder, antall, årgang, land, druesort, vintype, plassering. Sortering på: rødvin/hvitvin/rosé/musserende, land, region, årgang, produsent. Søk på navn. Design: elegant, inspirert av en eksklusiv digital vinkjeller, mørke/varme farger, ryddige kategorier, enkel navigasjon — brukbart også for ikke-teknisk interesserte.

### 6. Matmatching og anbefalinger
Vis per vin: anbefalte matretter, ingredienser/smaker som passer, serveringstemperatur, hverdagsmat vs. spesiell middag, tips om dekantering/servering. Egen funksjon: velg en matrett (biff, lam, fisk/sjømat, ost, pasta, vilt, dessert) → få opp hvilke viner i VÅR EGEN samling som passer.

Presisering av "ikke finn på informasjon": detaljer om den spesifikke flasken (pris, hvor kjøpt, notater) skal aldri diktes opp — bruk bare det jeg har registrert. Generell vinfaglig kunnskap (smaksprofil for drue/region, standard matmatch-regler, serveringstemperatur) kan du bruke normalt, siden det ikke er noe jeg skal ha registrert manuelt selv. Er du i tvil om noe er flaskespesifikt eller generelt, spør.

### 7. Teknisk arkitektur
- Unity + C# for spillmekanikk
- Blender for 3D-modellering
- ScriptableObjects for grunndata per vintype der det passer
- Separat lagringsløsning for den DYNAMISKE vinsamlingen (ikke i ScriptableObjects) — JSON eller SQLite, vurder opp mot flerbruker-valget i STEG 0
- Prefabs for vinflasker og vinskap
- Unity UI for oversikter og menyer

Skill tydelig mellom:
1. Grunndata per vintype
2. Individuelle flasker
3. Antall flasker
4. Fysisk plassering
5. Historikk over flasker tatt ut/lagt til

### 8. Design og brukeropplevelse
Realistisk og eksklusivt uttrykk — skal føles som å være i vår faktiske hytte. Vinsamling: mørke/varme farger, gode flaskebilder, ryddige kategorier, lett navigasjon, oversiktlige detaljvinduer, enkle legg-til/rediger-funksjoner. Skal være enkelt å bruke også for ikke-tekniske brukere.

### 9. Lagring og synkronisering
Alt skal lagres varig: lagt til vin, fjernet flaske, flyttet flaske, endret antall, redigert info — alt skal være der neste gang spillet startes, og (avhengig av STEG 0-valget) oppdatert for alle brukere. Unngå dobbeltregistrering og tap av data. Legg til mulighet for sikkerhetskopiering/eksport av vinsamlingen.

## Git
Commit etter hvert steg som er bygget og testet, med beskrivende commit-meldinger. Aldri rebase eller force-push uten å spørre.
