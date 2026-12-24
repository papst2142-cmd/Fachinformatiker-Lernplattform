# Laternenwacht (Arkade-Prototyp, Weisung ARK-1)

Ein Raum der Klosterruine mit dem Weg des Totenbeschwörers. Dieser Ordner enthält nur Daten, der Code liegt in
`src/Lernplattform.Godot/src/Arkade/Rpg/` (Regeln ohne Godot in `Logik/`, Prüfungen in `tests/Lernplattform.Tests/ArkadeRpgTests.cs`).

| Ordner | Inhalt |
|---|---|
| `daten/` | alle Zahlen (`zahlen.json`), der Raum als Textkarte mit Wellen (`raum_kreuzgang.json`), alle Texte (`texte.json`) |
| `grafik/` | Bauteile, Bewegungen, Schwert, Oberflächen (Shader) |
| `ton/` | Geräusche und Hintergrundschleife |
| `werkzeug/` | Python-Erzeuger für Bauteile, Töne und die Auswahl der Bewegungen (kommen nicht ins Paket) |

## Herkunft
| Datei | Quelle | Lizenz |
|---|---|---|
| `grafik/ruine.glb`, `ton/*.wav`, `*.gdshader` | selbst erzeugt (`werkzeug/`) | eigene |
| `grafik/bewegungen.glb` | Quaternius, Universal Animation Library (23 Bewegungen, unverändert) | CC0 |
| `grafik/schwert.fbx` | Quaternius, Medieval Weapons Pack (`Sword.fbx`, unverändert) | CC0 |

Der Held ist die Figur, die die App mitgibt. Skelettkrieger, Aschling und Seelenfresser sind eigene einfache Körper (`RpgKoerper.cs`).

## Steuerungshinweise
Tasten stehen nur auf der Steintafel im Boden (Lage: `"tafel"` in der Raumdatei, gemalt von `ArkadeSchild`) und in der Pause, nie eingeblendet. Die Leiste oben zeigt
nur Zustände. Das prüfen die Eingabeprobe und `ArkadeRpgTests`, auch gegen doppelte Tasten (`RpgAufgaben`).

## Prüfen
    bash werkzeuge/arkade/arkade.sh bauen arkade_laternenwacht
    bash werkzeuge/arkade/arkade.sh starten arkade_laternenwacht -- --kleidung peasant --grafik hoch
    … -- --rpg-eingabeprobe                          # alle Steuerungen mit echten Eingaben, Rückgabewert 0 = gut
    … -- --rpg-probe --rpg-bilder <ordner> 20,50     # automatischer Spieler, Bilder nach Spielsekunden
    … -- --rpg-probe --rpg-bilder <ordner> 5 --rpg-rundum   # Handlaterne nah aus vier Richtungen
    … -- --rpg-probe --rpg-bilder <ordner> 1 --rpg-controller   # Steintafel wie mit Controller (mit --touch wie am Handy)
    … -- --rpg-probe --rpg-zaehlen                 # höchste Zeichenaufrufe und Dreiecke einer ganzen Runde
    … -- --rpg-probe --rpg-messen                  # ganze Runde messen: Faust um den Bügel, Durchdringung der Figuren, Blick ins Leere
    … -- --rpg-probe --rpg-messen ohne-bild        # dasselbe schneller, ohne Blick ins Leere
Gegenproben dazu (die Messung muss dann Fehler zeigen): `--rpg-ohne-faust`, `--rpg-ohne-abstand`, `--rpg-ohne-ausweichen` (Laterne). `--rpg-ohne-seelen`: der automatische
Spieler gibt keine Seelen aus und verliert meist, damit auch der Fall des Helden gemessen wird.
