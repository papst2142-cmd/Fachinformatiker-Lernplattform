Schwächere Tablets starten das Spiel mit 30 Bildern je Sekunde, die Figur geht beim Loslassen des Sticks nicht mehr ein Stück zurück, und einige Knöpfe im Spiel reagieren schneller.

- Beim ersten Spielen nach einer neuen Installation misst das Spiel einmal, ob dein Gerät 60 Bilder je Sekunde gleichmäßig schafft. Schafft es das nicht, stellt es die Grafik auf 30 Bilder je Sekunde, die dann gleichmäßig kommen; das Bild sieht sonst genau gleich aus. Das geschieht nur, wenn du die Grafikstufe nie selbst gewählt hast. Eine eigene Wahl bleibt immer, und in den Optionen kannst du jederzeit jede Stufe wählen.
- Lässt du den Stick los, federt der Daumen oft kurz über die Mitte hinaus in die Gegenrichtung. Die Figur ging dann ein kleines Stück zurück. Das filtert das Spiel jetzt heraus. Willst du wirklich umkehren, wirkt ein deutlicher Ausschlag in die Gegenrichtung sofort und ein kleiner nach etwas mehr als einer Zehntelsekunde.
- Das Spiel-Handy mit „Aufträge“ öffnet schneller: die Liste der erledigten Aufträge wird erst gebaut, wenn du den Reiter „Erledigt“ wählst. Tippst du auf einen Ort der Karte, sucht das Spiel den Weg schon, während dein Finger noch auf dem Bildschirm liegt.
- Der Problembericht („Bericht senden“) zeigt jetzt genauer, wohin die Zeit eines Bilds geht (bis der Bildschirm das Bild übernimmt, Kopieren des 3D-Bilds, Zeichnen der Oberfläche, Warten der Grafik) und den Takt der Grafik, dazu das Ergebnis der Messung nach dem Start. Bei jeder Zeile „zurück gegen die Gehrichtung“ steht jetzt auch, wenn eine Wand die Figur seitlich abgleiten ließ, wenn sie im Bild davor um eine Ecke ging oder wenn die Kamera die Figur nach einer Wende einholt.
- Die Grafik verwirft am Ende jedes Bilds Zwischenspeicher, die niemand mehr liest. Das spart auf Tablets Arbeit; das Bild bleibt genau gleich.
- Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.20.4**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.20.4-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.20.4-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.20.4-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.20.4-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
