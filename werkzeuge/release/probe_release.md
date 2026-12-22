Fehlerbehebungen im Spiel: Wartende an Festtagen, Gehwege an Ostern und gleichmäßigere Bilder in großen Städten.

- An Festtagen (zum Beispiel Weihnachten) stimmt das Bild jetzt auch, wenn das Spiel am Abend startet und danach der Tag beginnt: die Leute an den Haltestellen und die Namen der Häuser sind wieder da.
- An Ostern sind die Gehwege wieder grau. Vorher hat ein buntes Osterei die Gehwege in seiner Nähe rosa oder orange gefärbt.
- Die hellen Leisten auf dem Dach des Kaufhauses haben jetzt gerade, geschlossene Kanten und fransen nicht mehr aus. Dieselbe Stelle ist auch an vier weiteren Häusern behoben.
- Hat ein Haus im Stadtbau-Werkzeug eine eigene Fassadenfarbe bekommen, ist sie im Spiel jetzt zu sehen, und die Struktur der Wand (Putz, Ziegel) bleibt.
- Beim Laden sehr großer Städte gibt es kürzere Hänger. Außerdem ist eine kleine Lücke im Boden der Stadt geschlossen.
- Die Messfassung aus A 1.67.0 bleibt noch: Beim Durchsehen durch Häuser wechselt das Spiel die Zeichenart, und die kleine Anzeige oben im Bild nennt sie. Beides kommt erst heraus, wenn das langsame Durchsehen behoben ist.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.67.1**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.67.1-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.67.1-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.67.1-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.67.1-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
