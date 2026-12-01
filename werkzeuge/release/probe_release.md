Der Block „Gerät und Hardware“ im Problembericht ist auf Android-Handys und -Tablets jetzt vollständig. Bisher standen dort an mehreren Stellen nur „unbekannt“ oder eine falsche Systemangabe.

- Die Zeile „Gerät“ nennt auf Android jetzt die Android-Version, die Stufe der Schnittstelle und den Prozessortyp, zum Beispiel „Handy · Android 17 (API 37) · arm64“, statt einer abgeschnittenen Linux-Angabe.
- Der Prozessor steht mit seinem Chip-Namen da (zum Beispiel „QTI SM8650“), dazu die Zahl der Kerne und der höchste Takt je Kerngruppe.
- Der freie Speicher im Datenordner wird auch auf Android gelesen und steht jetzt überall zusammen mit der Gesamtgröße da.
- Der Bildschirm nennt Bildpunkte, Dichte in dpi, die aktuelle und die höchste Bildrate (zum Beispiel 120 Hz), die Schriftgröße des Systems und ob das Gerät hoch oder quer gehalten wird.
- Wurde das Spiel in dieser Sitzung noch nicht geöffnet, nennt die Zeile „Grafik“ die zuletzt bekannte Grafik mit dem Zusatz „aus früherer Sitzung“.
- Neu ist die Zeile „Energie“: Energiesparmodus an oder aus, Wärmestufe des Geräts, Akkustand und ob das Gerät gerade lädt. Das hilft, Ruckeln zu erklären. Am PC steht dort „unbekannt“.
- Persönliches kommt weiterhin nie in den Bericht: kein Gerätename, keine Seriennummer, keine Geräte-Kennung. Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.35.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.35.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.35.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.35.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.35.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
