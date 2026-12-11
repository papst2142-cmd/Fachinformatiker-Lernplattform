Die neue Darstellung des Spiels läuft ruhiger, und die Kamera der Ich-Sicht landet nicht mehr in Fahrzeugen.

- Die Bedienelemente (Kopfzeile, runde Knöpfe, Sticks) werden nur noch neu aufgebaut, wenn sich an ihnen etwas ändert, und nicht mehr in jedem Bild. Beim Stehen und Gehen braucht das Spiel dadurch deutlich weniger Arbeit und Speicher je Bild. Aussehen und Bedienung bleiben gleich.
- Das Licht der Tageszeit wird beim Gehen nur noch dann neu gesetzt, wenn man den Unterschied sehen kann.
- Ich-Sicht: Stehst du auf dem Gleis oder auf der Straße, während ein Zug, ein Bus oder ein Auto durch dich hindurchfährt, springt die Kamera für diese Zeit hinter die Figur und danach wieder in die Ich-Sicht. Vorher sah man das Innere des Fahrzeugs. Das gilt im bisherigen Spiel und in der neuen Darstellung.
- Im Problembericht zeigt die neue Darstellung die Rechenzeit des Spiels und die Zeit fürs Zeichnen getrennt. Für Messungen lassen sich die Bedienelemente ausblenden: drei Sekunden lang auf die Kopfzeile drücken (noch einmal drei Sekunden blendet sie wieder ein).
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.58.1**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.58.1-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.58.1-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.58.1-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.58.1-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
