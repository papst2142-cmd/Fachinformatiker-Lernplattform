Das Gehen im Spiel ruckelt auf Tablets seltener, und der Problembericht zeigt jetzt auch, wie lange die Grafik eines Geräts für ein Bild braucht.

- Bleibst du beim freien Gehen stehen, schreibt das Spiel die gegangene Zeit in den Spielstand. Das geschah bisher mitten im Zeichnen eines Bilds; am Tablet stand das Bild dabei bis zu einer Zwanzigstelsekunde still. Jetzt wird es gleich nach dem Bild geschrieben. Was geschrieben wird, bleibt genau gleich.
- Der Problembericht („Bericht senden“) zeigt jetzt alle 10 Sekunden und bei jedem langsamen Bild, wie lange die Grafik des Geräts für das 3D-Bild brauchte und wie lange es dauerte, bis der Bildschirm das Bild übernommen hat, dazu die Größe des 3D-Bilds und die eingestellte Zahl der Bilder je Sekunde. Bei einem langsamen Bild steht außerdem, was in diesem Moment neu in die Grafik geladen wurde und welcher Knopf einen Finger bekam (auch wenn du auf seine Schrift getippt hast).
- Die Zeilen „zurück gegen die Gehrichtung“ im Bericht zählen jetzt nur noch, was wirklich zurückgeht: die Figur gegen ihre Richtung, die Kamera nur, wenn sie sich von der Figur entfernt. Holt die Kamera nach einer kurzen Umkehr der Figur auf, zählt das nicht mehr. Jede Zeile nennt den Anlass, zum Beispiel einen Stick, der beim Loslassen kurz in die Gegenrichtung zeigte.
- Am PC ändert sich nichts Sichtbares. Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.20.3**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.20.3-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.20.3-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.20.3-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.20.3-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
