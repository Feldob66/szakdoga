# szakdoga

Szakdolgozati projekt: kétjátékos, osztott képernyős minigolf Unityben.

## Játék

- Két játékos egy gépen, bal oldalon a narancs, jobb oldalon a zöld golyó.
- Lövés: a golyóra kattintva hátrahúzni, majd elengedni. A pontok előre mutatják a pályát.
- Kamera forgatása: jobb egérgomb lenyomva a saját képernyőfélen.
- 9 lyuk, lyukanként legfeljebb 13 ütés. A kevesebb összes ütés nyer.
- Lyukak között a lemaradó játékos választ elsőként: effekt valamelyik golyóra, vagy új pályaelem a pálya elejére vagy végére. A sebesség-effektek választása még nincs bekötve, a választás jelenleg csak törli a golyó effektjeit.

## Megnyitás

- Unity 6000.3.11f1 (Unity Hub-bal), Universal Render Pipeline, Input System.
- Kezdő jelenet: `Assets/Scenes/MainMenu.unity`. A teljes játék a `Track 1` jelenetben van, ez építi a pályát a `MapBuilder`-rel.

## Felépítés

| Fájl | Feladat |
|---|---|
| `Assets/Scripts/PlayerController.cs` | Golyó: célzás, pályaelőnézet, lövés, pattanás, körváltás |
| `Assets/Scripts/MenuController.cs` | Menük, szünet, eredménytábla, lyukak közti választás |
| `Assets/Scripts/MapBuilder.cs` | Pálya felépítése elemekből, új elemek beszúrása |
| `Assets/Scripts/ScoreHandler.cs` | Eredménytábla kitöltése |
| `Assets/Scripts/TurnDisplay.cs` | Ki következik kijelzés |
| `Assets/Scripts/InitialSpawn.cs` | Játékosok és osztott képernyő létrehozása |
| `Assets/Scripts/CameraController.cs` | Golyót követő, forgatható kamera |
| `Assets/Scripts/VortexHole.cs` | A lyuk közelében a golyót a közepe felé húzza |
| `Assets/Scripts/IBounceStrategy.cs` és megvalósításai | Pattanás számítása (stratégia minta) |

Pályaelemek: Kenney Minigolf Kit (`Assets/kenney_minigolf-kit`).

## Dokumentáció

A gyökérben: `Funkcionális Specifikáció.docx` és `Rendszerterv.docx`.
