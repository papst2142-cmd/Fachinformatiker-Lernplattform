Das Spiel kann jetzt über Vulkan zeichnen und läuft auf Tablets wieder flüssig: die Grafikkarte hat deutlich weniger Arbeit mit den Oberflächen. Dazu zeigen jetzt alle Hauswände eine sichtbare Struktur in ihrer eigenen Farbe, und einige kleine Fehler an Türen, Fenstern und Dächern sind behoben.

- Die feine Tiefenstruktur der Oberflächen (Steine, Putz, Rinde) zeichnet das Spiel nur noch in der Nähe; aus der Ferne war sie ohnehin nicht zu sehen. Die Filterung der Oberflächen richtet sich nach der Grafikstufe (bei „Mittel“ geringer, bei „Niedrig“ aus, bei „Hoch“ wie bisher). Im Sommer ist die Grafikkarte damit wieder so wenig ausgelastet wie vor den Jahreszeiten.
- Das Programm übersetzt seine Zeichenprogramme für die Grafikkarte nur noch einmal je Start. Jede weitere 3D-Ansicht öffnet sich dadurch schneller.
- Rechner ohne eigenen Grafikchip rechnen die Karte für Laub und Wassertiefe nicht mehr, weil sie sie nicht zeigen. Das spart beim Wechsel in die Stadt Rechenzeit; das Bild bleibt gleich.
- Jede Hauswand zeigt jetzt eine Struktur (Putz, Ziegel, Stein) in ihrer eigenen Farbe, auch beige, braune und graue Wände.
- Die Türplatte am Kaufhaus ragt nicht mehr in das Fenster darüber. Fenster- und Türrahmen haben gerade Oberkanten. Büsche zeigen keine Dachziegel mehr.
- Im Winter: Dachfenster liegen nicht mehr unter Schnee, und Schnee am Dachrand hat dieselbe Farbe wie auf dem Dach. Grünblaue Dächer werden im Herbst nicht mehr wie Pflanzen gefärbt.
- Kleine Leisten und Stufen an den Wänden (zum Beispiel neben der Tür des eigenen Zuhauses) sind nicht mehr heller als die Wand darunter.
- Neuer Zeichenweg Vulkan: das Spiel zeichnet die Stadt auf Geräten, die Vulkan sicher beherrschen, über Vulkan; das spart Prozessorzeit und Wärme. In den Optionen unter „Zeichenweg“ wählst du „Automatisch (empfohlen)“ oder „OpenGL“. Gibt es mit Vulkan einen Fehler, zeichnet das Spiel ohne Unterbrechung mit OpenGL weiter.
- Der Problembericht nennt auf allen Geräten, auf welchem Weg das Spiel zeichnet (Vulkan oder OpenGL) und warum.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.52.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.52.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.52.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.52.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.52.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
