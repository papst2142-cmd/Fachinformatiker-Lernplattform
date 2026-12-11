Mehrere Korrekturen der neuen Darstellung des Spiels. Diese Version enthält auch die Korrektur aus A 1.58.2, die nicht eigens veröffentlicht wurde.

- Aus A 1.58.2: Schaute man mit der Kamera weit von der Spielfigur weg (zum Beispiel neben die Weihnachtsbahn), lag unter Wiesen, Wegen und Straßen der noch nicht geladenen Stadtteile eine graue Fläche. Jetzt zeigt die neue Darstellung dort den Boden der Jahreszeit, bis der Stadtteil geladen ist.
- Fest-Gestalten: Auf der Grafikstufe Niedrig waren bisher nur halb so viele Fest-Gestalten unterwegs, zum Beispiel fehlte beim Weihnachtsmann ein Teil der Geschenke. Jetzt sind auf jeder Stufe alle Fest-Gestalten vollständig zu sehen; nur die Autos bleiben auf Niedrig halbiert. Das gilt im bisherigen Spiel und in der neuen Darstellung.
- Parks liegen in der neuen Darstellung genau auf dem Boden und haben keine sichtbare Kante mehr. Im bisherigen Spiel liegt die Parkfläche flach knapp über dem Boden, ohne Seitenwände.
- Steht man hinter einer Hauswand, wird sie in der neuen Darstellung in einem gröberen, ruhigeren Muster durchsichtig, und das Spiel läuft dabei flüssiger.
- Der Zug zeigt in der neuen Darstellung keine flackernden Streifen mehr an den Wagen.
- Im Problembericht (Optionen, Diagnose) lässt sich ein sehr langer Bericht jetzt ohne Wartezeit öffnen und flüssig rollen.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.58.3**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.58.3-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.58.3-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.58.3-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.58.3-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
