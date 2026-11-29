Beim Start des Spiels erscheint kein veraltetes Menü mehr.

- Bisher war beim Öffnen des Spiels auf jedem Gerät kurz eine Leiste mit „Einrichten“, „Orte“, „Ich-Sicht“, dem Handy-Knopf und „Spiel verlassen“ zu sehen, dazu oben links die Karte „3D startet …“, bevor die Auswahl der Spielstände kam. Dieses Menü gibt es so im Spiel nicht mehr.
- Dasselbe gilt nach dem Antippen von „Starten“: bis das erste Bild der Stadt zu sehen ist (ohne 3D: bis die Liste der Orte steht), erscheinen keine Knöpfe und keine Kopfzeile mehr. Danach sieht das Spiel genau aus wie bisher.
- Dauert das Laden länger als einen kurzen Augenblick (0,3 Sekunden), steht in der Mitte ein kleines Ladezeichen mit „Wird geladen …“, statt dass nur eine leere Fläche zu sehen ist. Es ist dasselbe Ladezeichen wie an anderen Stellen der App, passt sich der gewählten Farbe an, wächst mit großer Schrift mit und wird vom Screenreader vorgelesen. Es verschwindet von selbst, sobald die Auswahl der Spielstände oder das Spiel da ist.
- Kann das Spiel ausnahmsweise nicht geladen werden, ist wie bisher der Knopf „Spiel verlassen“ zu sehen.
- Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.22.1**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.22.1-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.22.1-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.22.1-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.22.1-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
