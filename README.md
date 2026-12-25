# Hyttespill

Loftstua på hytta gjenskapt i 3D, med en digital vinsamling som hele familien deler. Flaskene står fysisk i to vinskap i spillet, og skapene og menyen viser alltid det samme.

![Loftstua med en flaske i hånden](docs/bilder/hender_flaske.jpg)

## Spill

- **Nettside:** [hytteprosjekt-b735b.web.app](https://hytteprosjekt-b735b.web.app), på PC, Mac og mobil. Krever innlogging, men du kan se deg rundt med prøveviner uten.
- **Mac-app:** bygges fra Unity, se under.

| Tast | Handling |
|---|---|
| WASD og mus | Gå og se rundt |
| E | Åpne skap, ta og sette inn flasker |
| C | Bøy deg |
| I | Info og mat for flasken du holder |
| Q | Sett flasken tilbake |
| M | Vinsamlingen |

På mobil er det knapper på skjermen.

## Innhold

- To vinskap: rødvin til venstre og hvitvin til høyre, med 96 plasser hver
- Søk, filtrering, historikk, flaskebilder og sikkerhetskopi
- Opplysninger om hver vin med kilde, og forslag til vin ut fra maten
- Import av kjellerlisten fra Vivino

## Utvikling

Laget med Unity 6000.7.1f1 (URP), C#, Blender og Firebase.

1. Åpne mappen i Unity, og scenen `Assets/Scenes/Loftstue.unity`.
2. Legg `firebase.json` i `Assets/Resources`. Den er ikke med i git:

   ```json
   { "prosjektId": "...", "apiNokkel": "..." }
   ```

3. Trykk Play, eller bygg med **Hytte > Lag spillet som Mac-app** eller **Hytte > Lag spillet som nettside**. Resultatet havner i `Build`.

Testene kjøres under **Window > General > Test Runner > EditMode**.

| Mappe | Innhold |
|---|---|
| `Assets/Skript` | Spillet, menyen og vinsamlingen |
| `Assets/Tester` | Automatiske tester |
| `Blender` | 3D-modellene og skriptene som lager dem |
| `Firebase` | Tilgangsregler for databasen |
| `docs` | [Vinsamlingen](docs/vinsamling.md) og [romoversikten](docs/romoversikt.md) |
