Die neue Darstellung des Spiels (Optionen, „Spiel: neue Darstellung (Test)“) ist jetzt ein richtiges Spiel und nicht mehr nur eine Stadt zum Anschauen.

- Du legst deine Spielfigur an oder spielst mit deiner bisherigen Figur und deinem Spielstand weiter; es ist derselbe Spielstand wie im bisherigen Spiel.
- Die Tafel des Spiels ist da: Aufgaben, Firma, Geschäfte, PC, Reisen und Übersicht wie gewohnt, auf dem PC und auf dem Handy.
- Oben zeigt eine Kopfzeile Tag und Uhrzeit, dazu Hinweise; Handlungen am Ort (Taste F am PC, runder Knopf am Handy) und das Spiel-Handy mit Karte, Aufgabenliste und Übersicht gehen wie bisher.
- Kamera wie im bisherigen Spiel: folgt der Figur, Wände vor der Figur werden durchsichtig, Ortsschilder, Karte der Stadt und ein Knopf für die Ich-Sicht.
- Türen, Innenräume und Aufgaben: du kannst Häuser betreten, mit Personen sprechen, Aufgaben annehmen und erledigen und deine Wohnung einrichten.
- Die Stadt wird beim ersten Start einmal berechnet und gespeichert; ab dem zweiten Start lädt sie deutlich schneller.
- Hängt der Grafikweg beim ersten Start (zum Beispiel Vulkan auf manchen Tablets), startet das Spiel jetzt sicher mit OpenGL neu, statt zur App zurückzukehren.
- Die Android-App ist kleiner (etwa 240 statt 306 MB).
- Das bisherige Spiel bleibt unverändert; Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.57.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.57.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.57.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.57.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.57.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
