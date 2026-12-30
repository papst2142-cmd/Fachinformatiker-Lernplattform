# Arkade-Spiele (Prototypen, Weisungen ARK-1 und ARK-2)

Je Spiel ein Ordner `arkade/<kennung>/` mit **nur Daten** (Szenen, Level, Grafik, Töne, Texte, Zahlen). Der Spiel-Code liegt in der App:
gemeinsam in `src/Lernplattform.Godot/src/Arkade/` und `src/Logik/Arkade*.cs`, je Spielart in `src/Arkade/<spielart>/`.
Die gemeinsamen Dateien, `arkade/wirt/` und `werkzeuge/arkade/` ändert nur der Zweig `claude/arkade-grundlage`.

Gemeinsame Grundlage, die jedes Spiel bytegleich übernimmt (Weisung ARK-122: `ArkadeBelegung.cs` gehört fest dazu, ohne sie übersetzt
`ArkadeEingabe.cs` nicht): `arkade/wirt/` (`Wirt.cs`, `Wirt.tscn`, `project.godot`, `export_presets.cfg`, `ArkadeWirt.csproj`),
`werkzeuge/arkade/arkade.sh`, in `src/Lernplattform.Godot/src/Arkade/` `ArkadeEingabe.cs`, `ArkadeSpiel.cs`, `ArkadeKontext.cs`, `ArkadeLader.cs`,
`ArkadeEnde.cs`, `ArkadeFenster.cs`, `ArkadeFlaeche.cs`, `ArkadeSchild.cs`, `ArkadeFesthalten.cs`, `ArkadeFadenkreuz.cs`, `ArkadeTouchKnoepfe.cs`,
`ArkadeTouchSticks.cs`, und in `src/Lernplattform.Godot/src/Logik/` `ArkadeBelegung.cs`.

Regel für Tests (ARK-125a, ARK-127a): Gemeinsame Tests prüfen nur gemeinsame Dateien (die Liste oben, `arkade/wirt/`), nie einen Spielordner
(`jumprun/`, `sidescroller/` …) und nie Daten eines Spiels (`arkade/<kennung>/`). Was nur für ein Spiel gilt, steht in einer eigenen Testdatei des
Spiels (z. B. `ArkadeNeustart*Tests`); dieselbe Prüfregel darf es dort wiederverwenden (z. B. `ArkadeFesthaltenTests.Funde`). Sonst wird der gemeinsame
Test auf den Zweigen der anderen Spiele rot. Wer die Grundlage liefert, prüft das vor jeder Lieferung selbst
(`grep -ln '"jumprun"\|"sidescroller"\|"arkade", "arkade_' tests/Lernplattform.Tests/Arkade*Tests.cs | grep -v ArkadeNeustart`
muss leer sein; für weitere Spielordner deren Namen dazunehmen).

## Ein Spiel anlegen
1. `arkade/<kennung>/arkade.json`:
   `{"kennung":"arkade_x","titel":"X","stand":1,"braucht_app":"1.67.3","startszene":"res://arkade/arkade_x/start.tscn","erfolge":["arkade_x_geschafft"]}`
2. `arkade/<kennung>/start.tscn`: die Wurzel hat ein Skript, das von `ArkadeSpiel` ableitet und `Beginnen()` überschreibt.
   Alles über `Kontext` (Speicherort, Ton, Musik, Grafik, Touch, Figur). Ende mit `Beenden(punkte)`, auch beim Verlassen über die Pause;
   Erfolg mit `Erfolg(kennung)`.
   Braucht das erste Bild mehrere Bilder (z. B. Figuren und Halle nacheinander): `MeldetErstesBild` mit `true` überschreiben und
   `ErstesBildFertig()` rufen, sobald es steht; bis dahin bleibt das Ladebild des Wirts über allem (ARK-122a). Ohne das: wie bisher sofort.
   Tasten umlegen (z. B. in der Pause): `ArkadeEingabe.Belegen(aufgabe, "P")` oder `"Maus links|rechts|Mitte"`; Controller-Knöpfe bleiben,
   beim Verlassen des Spiels kommt die alte Belegung zurück (ARK-122, Probe des Wirts `--belegenprobe`).
   Jede Änderung der Belegung meldet `ArkadeEingabe.Umbelegt`; `ArkadeSchild` beschriftet sich daraufhin sofort selbst neu (ARK-137, dieselbe Probe).
   Eine Tafel kostet zwei Dreiecke und so viel Zeit wie ein fertiges Bild, egal wie viel darauf steht (ARK-141); die Grafikkarte rechnet es nur bei einer
   Änderung einmal (Godots `DrawableTexture2D`, ARK-144). Darum `Bauen` nie je Bild rufen; eigene Schilder mit `ArkadeSchild.Bauen`, nie je Zeichen ein Rechteck.
   Dateien des Spiels nur über `ArkadeFesthalten.Laden<T>(pfad)` laden (nie `GD.Load`), große wechselnde Bilder über `LadenAnstatt` (ARK-137).
3. Eingabe nur über Aktionen: Namen in `ArkadeBelegung`, Laufen über `ArkadeEingabe.Richtung()`, Zielen mit dem rechten Stick über
   `ArkadeEingabe.ZielRichtung()` (rundum 360 Grad, Länge 1, `null` = losgelassen) oder `Ziel()` (mit Länge, für Zeiger und Kamera).
   Braucht ein Spiel einen anderen Controller-Knopf: `ArkadeEingabe.Knopf(aufgabe, "A")` nach `Einrichten`, einen zweiten dazu:
   `KnopfZusaetzlich(aufgabe, "LB")`; beides gilt nur, solange das Spiel läuft.
   Jedes Spiel ist auch am Tablet voll spielbar, mit Controller und mit dem Finger:
   `ArkadeTouchSticks` legt links und rechts einen Stick auf den Bildschirm (Godots `VirtualJoystick`), die dieselben Aktionen auslösen
   wie die Sticks des Controllers; `ZiehenLoestAus` = Aufgabe, die gedrückt ist, solange der rechte gezogen wird (Schießen).
   `ArkadeTouchKnoepfe` legt runde Knöpfe dazu. Beide sind nur beim Bedienen mit dem Finger zu sehen; in Pause und Tafeln `An = false`.
   Godot macht aus dem ersten Finger zusätzlich eine linke Maustaste: diese am Tablet nicht belegen, sonst schießt schon der linke Daumen
   (`MausSchiesst` nur ohne Touch), oder `Input.EmulateMouseFromTouch` ausschalten, solange die Sticks zu sehen sind.
   Einhängen: Sticks nach `Einrichten`, dann Knöpfe, dann Tafeln. Vorbild: `jumprun/Anzeige.cs`.
4. Meldungen „invalid UID … using text path instead“ beim Laden aus dem Paket sind ohne Folge (Godot nimmt den Pfad).

## Bauen und starten
    bash werkzeuge/godot/holen.sh                      # einmal: Godot 4.8 .NET
    bash werkzeuge/arkade/arkade.sh bauen arkade_x     # Paket und Linux-Programm unter /tmp/arkade/arkade_x
    bash werkzeuge/arkade/arkade.sh starten arkade_x -- --touch --grafik niedrig
    bash werkzeuge/arkade/arkade.sh windows arkade_x   # Windows-Testprogramm als zip, nur zum Ausprobieren (kein Release),
                                                       # dazu die Beigaben aus werkzeuge/arkade/windows/arkade_x/ (LIESMICH.txt, .bat)
    bash werkzeuge/arkade/arkade.sh vorbereiten arkade_x   # nur Projekt, dann: godot --path /tmp/arkade/arkade_x/projekt

`bauen` und `windows` bauen Godots Grafik-Programme gleich mit (kürzerer erster Start). Dafür brauchen sie `xvfb-run` und Vulkan ohne Grafikchip
(Lavapipe). Am Ende muss „Grafik-Programme sind mitgebaut“ stehen, sonst geht das Programm nicht an Nico.

`Kontext.Figur` liefert im Wirt den Mann aus der Stadt (`--kleidung alltag|ranger|peasant|anzug|hemd|jacke`). Seine Teile kommen aus
`src/Lernplattform.Godot/figuren/`, bleiben unverändert und gehören nie in ein Spiel-Paket; Bewegungen bringt jedes Spiel selbst mit.

Angaben des Wirts: `--kennung`, `--paket <ordner>` (ohne: direkt aus dem Projekt), `--touch`, `--grafik niedrig|mittel|hoch` (ohne Angabe niedrig, wie in der App), `--stumm`, `--kleidung <name>`,
`--app <version>`, `--nur-pruefen`, `--start-alt` (ohne Startbild, nur Gegenprobe; ohne Bildschirm, also mit `--headless`, laedt der Wirt immer direkt ohne Startbild), `--fenster-alt` (Gegenprobe ohne Mindestgroesse des Fensters; sonst am PC mindestens `min_fenster` aus `arkade.json`, z. B. "1600x900", ohne Angabe 1280 x 720), `--beendenprobe "Text des Knopfs" [--womit Maus|Enter|Leertaste|Controller|Finger]`, `--belegenprobe [--belegenprobe-alt taste|ohne-aufraeumen]` (Tasten umlegen und zurücklegen, ARK-122, auch ohne Bildschirm). Alles andere liest das Spiel selbst mit `OS.GetCmdlineUserArgs()`.
Protokoll: `WIRT Paket …`, `WIRT Erfolg …`, `WIRT Beendet …`.
