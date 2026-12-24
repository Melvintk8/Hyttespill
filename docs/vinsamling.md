# Vinsamlingen

Valgt 2026-12-24: Firebase Firestore, én innlogging per person, alle kan endre. Ingen frakoblet modus.

## Rekkefølge
1. **Kjerne med regler og tester, lagret lokalt (bygget 2026-12-24)**
2. Firestore og innlogging (Melvin oppretter Firebase-prosjektet)
3. **Flasker i skapene som kan plukkes opp og flyttes (bygget 2026-12-24)**
4. Menyen med søk, detaljer og «Legg til vin»
5. Matmatching

## Slik henger det sammen
Koden ligger i `Assets/Skript/Vinsamling`, navnerom `Hytte.Kjeller`. Skriptene under «I spillet» bruker den.

| Fil | Ansvar |
|---|---|
| `Vinsamling.cs` | Den ene kilden for både skap og meny. Alle endringer går hit, og `Endret` varsler når noe er lagret |
| `Modell.cs` | Vin, flaske og hendelse |
| `Plassregister.cs` | De 129 plassene, naboer og lag |
| `Lager.cs` | `IVinlager`, som Firestore skal oppfylle, og reglene som alltid gjelder |
| `FilVinlager.cs` | Foreløpig lagring i `vinsamling.json` i spillets datamappe, med forrige utgave som `.bak` |
| `Sikkerhetskopi.cs` | JSON som kan leses inn igjen, og CSV til regneark |
| `Sok.cs` | Søk, filter og sortering |

## I spillet
Komponentene legges på og kobles av Hytte > Bygg loftstua på nytt.

| Skript i `Assets/Skript` | Ligger på | Ansvar |
|---|---|---|
| `Vinkjeller.cs` | Vinkjeller | Holder samlingen som alt i scenen deler |
| `Vinskap.cs` | Begge vinskapene | Viser flaskene på plassene sine, og finner plassen det siktes på |
| `Hand.cs` | Spiller | Åpner skap, tar, flytter og tar ut flasker |
| `Flaskevisning.cs` | Flaskeprefaben | Kapselfarge etter vintype, og bredere form for brede flasker |

- **Prøvesamling** på Vinkjeller er slått på til menyen er ferdig. Da brukes oppdiktede prøveviner i `vinsamling_prove.json`. Slås den av, brukes den ekte samlingen, som er tom.
- En flaske i hånden står fortsatt på den gamle plassen i samlingen til den er satt inn eller tatt ut.
- Kapselfarger: rød, hvit, rosa og gull for rødvin, hvitvin, rosé og musserende, ellers sort. Fargene viser typen, ikke hvordan den ekte flasken ser ut.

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
