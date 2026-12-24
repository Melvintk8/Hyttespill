# Vinsamlingen

Valgt 2026-12-24: Firebase Firestore, én innlogging per person, alle kan endre. Ingen frakoblet modus.

## Rekkefølge
1. **Kjerne med regler og tester, lagret lokalt (bygget 2026-12-24)**
2. Firestore og innlogging (Melvin oppretter Firebase-prosjektet)
3. Flasker i skapene som kan plukkes opp og flyttes
4. Menyen med søk, detaljer og «Legg til vin»
5. Matmatching

## Slik henger det sammen
Koden ligger i `Assets/Skript/Vinsamling`, navnerom `Hytte.Kjeller`. Ingenting skal legges på GameObjects ennå.

| Fil | Ansvar |
|---|---|
| `Vinsamling.cs` | Den ene kilden for både skap og meny. Alle endringer går hit, og `Endret` varsler når noe er lagret |
| `Modell.cs` | Vin, flaske og hendelse |
| `Plassregister.cs` | De 129 plassene, naboer og lag |
| `Lager.cs` | `IVinlager`, som Firestore skal oppfylle, og reglene som alltid gjelder |
| `FilVinlager.cs` | Foreløpig lagring i `vinsamling.json` i spillets datamappe, med forrige utgave som `.bak` |
| `Sikkerhetskopi.cs` | JSON som kan leses inn igjen, og CSV til regneark |
| `Sok.cs` | Søk, filter og sortering |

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
