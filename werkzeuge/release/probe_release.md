Korrekturen für das Tablet: flüssigeres Rollen im Lernteil und mehrere Fehler in der neuen Darstellung des Spiels behoben.

- Lernteil: Das Rollen im Dashboard hakte auf schwächeren Tablets spürbar. Das Dashboard wird jetzt nur noch neu aufgebaut, wenn sich an ihm etwas ändert, und während dein Finger auf dem Bildschirm liegt, bereitet das Programm keine anderen Seiten im Hintergrund vor. Der Problembericht zeigt jetzt auch, wie lange es vom Berühren bis zur Bewegung dauert.
- Spielstart: Die neue Darstellung lädt jetzt vollständig hinter dem Startbild, bis das Menü zur Wahl des Spielstands erscheint. Vorher war kurz eine Spielansicht ohne Bedienknöpfe zu sehen, die bei Bewegung hängen blieb.
- Durchsichtige Häuser: Steht ein Haus zwischen Kamera und Figur, wird es wie bisher durchsichtig, kostet auf dem Tablet aber deutlich weniger Rechenzeit, weil es jetzt vor allem anderen gezeichnet wird. Das Bild bleibt gleich. Der Problembericht zeigt die Zeit je Bild mit und ohne durchsichtiges Haus.
- Spiel-Handy: Auf der Karte und den anderen Seiten des Handys rollt die Anzeige wieder mit dem Finger, wo immer du wischst, nicht nur an der Leiste. Ein kurzes Antippen eines Orts bleibt ein Antippen.
- Wohnung einrichten: Aufgestellte Möbel lassen sich wieder durch Antippen auswählen, auch wenn du auf ihre Oberseite oder Vorderseite tippst. Danach kannst du sie in den Karton legen und neu aufstellen. Das gilt im bisherigen Spiel und in der neuen Darstellung.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.59.1**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.59.1-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.59.1-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.59.1-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.59.1-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
