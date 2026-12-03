Die Spielfigur geht an Zebrastreifen und Ampeln ohne Haken, und das Programm prüft einmal still, ob das Gerät die Grafik-Schnittstelle Vulkan kann.

- Am Zebrastreifen und an der Ampel lief die Figur oft erst ein Stück am Bordstein vorbei und dann zurück zum Übergang. Jetzt nimmt sie den direkten Weg zum Bordstein, wo der Gehweg dafür frei ist. Über die Straße geht sie wie bisher genau in der Mitte des Übergangs und quer zur Fahrbahn; die Fahrbahn betritt sie nie.
- Nach einem Update misst das Programm einmal kurz im Hintergrund, ob das Gerät Vulkan beherrscht und wie schnell es damit zeichnet. Dabei erscheint nichts auf dem Bildschirm; am PC läuft die Messung in einem eigenen kleinen Vorgang, damit das Programm auch bei einem Fehler im Grafiktreiber weiterläuft. Das Ergebnis steht im Problembericht und hilft bei der Entscheidung, ob das Spiel später mit Vulkan schneller zeichnen soll.
- Weil der Weg dadurch etwas kürzer wird, braucht die Figur, wenn sie draußen frei unterwegs ist (nach einem Tipp in die Stadt oder von dort zu einem Ort), manchmal einen Schritt weniger und damit etwas weniger Spielzeit. Steht sie an einem Ort und geht über die Ortsliste zu einem anderen, dauert der Weg genau so lange wie bisher.
- Das Bild der Stadt und die Bedienung bleiben gleich. Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.49.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.49.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.49.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.49.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.49.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
