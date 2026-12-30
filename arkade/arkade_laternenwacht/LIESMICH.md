# Laternenwacht (Automatenspiel, Neubau nach Konzept AR-7)

Schritt 1: eine Halle der Klosterruine, die Maus führt. Der Ordner enthält nur Daten, der Code liegt in `src/Lernplattform.Godot/src/Arkade/Wacht/`
(Regeln ohne Godot in `Logik/`, Prüfungen in `tests/Lernplattform.Tests/ArkadeWachtTests.cs`).

| Ordner | Inhalt |
|---|---|
| `daten/wacht_*.json` | alle Zahlen, die Halle, alle Texte, Zeichen und Leiste (SVG) |
| `grafik/wacht/` | Steinbilder, Aschling, weitere Bewegungen, Oberflächen (Shader) |
| `schrift/` | Alegreya und Alegreya Sans |
| `ton/wacht/` | Stimmung je Raumart, Schritte je Boden und Rüstung, Waffen- und Kampftöne (Schritte und Rüstung aus `werkzeug/neu/mische_schritte.py`, alle anderen aus `erzeuge_toene.py`) |
| `werkzeug/neu/` | Erzeuger für Bilder, Zeichen, Aschling und Töne, der Packer des Wachfeuers, dazu die Blickprobe (kommen nicht ins Paket) |

Aus der alten Fassung (Weisung ARK-1, `src/…/Arkade/Rpg/`) benutzt der Neubau weiter `ruine.glb`, `bewegungen.glb`, `schwert.fbx`, `kleidung.gdshader`, einige Töne und die Bausteine
`RpgBewegungen`, `RpgStoffe`, `RpgFaust`, `RpgLaternenlage`, `RpgTeilchen`. Der Rest der alten Fassung liegt noch daneben und wird erst nach der Abnahme aufgeräumt.

## Herkunft
| Datei | Quelle | Lizenz |
|---|---|---|
| `grafik/ruine.glb`, `ton/`, `*.gdshader`, `daten/wacht_zeichen.json`, die übrigen `grafik/wacht/*.png` | selbst erzeugt (`werkzeug/`) | eigene |
| `grafik/wacht/kulisse_*.png` | gerechnet mit `werkzeug/neu/erzeuge_kulisse.py` (Blender) und `packe_kulisse.py`: eigene Formen mit den Steinbildern des Spiels, dazu Modelle von Poly Haven (gothic_statue, lion_head, bull_head, marble_bust_01, kite_shield, antique_estoc, treasure_chest, wooden_bookshelf_worn, book_encyclopedia_set_01, brass_candleholders, fern_02, grass_medium_02, periwinkle_plant, rock_moss_set_01) und die Rinde bark_brown_02 | eigene, Vorlagen CC0 |
| `grafik/bewegungen.glb` | Quaternius, Universal Animation Library (23 Bewegungen, unverändert) | CC0 |
| `grafik/wacht/bewegungen2.glb` | Quaternius, Universal Animation Library 2 (10 Bewegungen, unverändert) | CC0 |
| `grafik/wacht/gangarten.glb` | Quaternius, Universal Animation Library 1 und 2 (Gehen und Joggen in acht Richtungen, Umdrehen; Bilder unverändert, jede Schleife beginnt mit dem linken Fuß, `werkzeug/neu/gangarten.py`) | CC0 |
| `ton/wacht/schritt_*`, `ton/wacht/ruestung_*` | Kenney, Impact Sounds und RPG Audio, gemischt mit `werkzeug/neu/mische_schritte.py` | CC0 |
| `grafik/wacht/aschling.glb` | Körper aus der Universal Animation Library (Quaternius), vereinfacht und umgeformt (`erzeuge_aschling.mjs`) | CC0 |
| `grafik/schwert.fbx` | Quaternius, Medieval Weapons Pack (`Sword.fbx`, unverändert) | CC0 |
| `schrift/*.woff2` | Alegreya, Alegreya Sans (Juan Pablo del Peral, Huerta Tipográfica) | SIL Open Font License 1.1, `schrift/OFL.txt` |

Der Held ist die Figur, die die App mitgibt.

## Kulisse
Nischen, Fenster, Gänge, Ranken, Bruchsteine an der Mauer und mitten im Raum, Gras und die Seiten von Truhe, Sarg, Grab, Regal und Altar sind Bilder statt Dreiecke (`WachtKulisse.cs`), je Abschnitt zwei
Ebenen im Bildstapel der Halle, ohne eigenen Zeichenaufruf. Aufgenommen sind sie aus der Richtung der festen Spielkamera: ändert sich Neigung oder Drehung in
`WachtBild.cs`, müssen sie neu gerechnet werden. Nie für Held und Gegner. Zum Vergleich: `--wacht-ohne-kulisse`, `--wacht-ohne-bewuchs`.

## Steuerungshinweise
Tasten stehen nur auf der einen Tafel am Start und in der Pause, nie eingeblendet. Die Leiste unten zeigt nur Zustände und Preise.

## Prüfen
    bash werkzeuge/arkade/arkade.sh bauen arkade_laternenwacht
    bash werkzeuge/arkade/arkade.sh starten arkade_laternenwacht -- --kleidung ranger --grafik hoch --wacht-protokoll /tmp/p.csv --wacht-ohne-gegner --wacht-ohne-pause
    python3 -I arkade/arkade_laternenwacht/werkzeug/neu/blickprobe.py /tmp/p.csv "Arkade Wirt" [bildordner]
Die Blickprobe bewegt den echten Zeiger und vergleicht mit den Knochen der gezeichneten Figur. Gegenprobe: dasselbe mit `--wacht-ohne-drehung`, dann muss sie durchfallen.
Ist die Halle voll (ohne `--wacht-ohne-gegner`), stehen im Protokoll je Bild auch Zeichenaufrufe und Dreiecke.
