Das Spiel startet ohne langes Einfrieren: der Bildschirm bleibt beim Betreten des Spiels beweglich, und der Problembericht zeigt genauer, wo die Zeit bleibt.

- Nach dem Laden des Spielstands baut das Spiel die Spielansichten, die Ortsliste und die Namensschilder jetzt in kleinen Schritten auf. Dazwischen kann das Bild weiterlaufen; vorher stand der Bildschirm dabei am Stück, auf manchen Tablets mehrere Sekunden.
- Die Innenräume werden beim Betreten jetzt vollständig im Hintergrund vorbereitet; der Bildschirm muss darauf nicht mehr warten.
- Die Messung „Spiel betreten“ endet jetzt erst am ersten Bild der Stadt nach dem Laden des Spielstands, nicht schon am leeren Himmel während des Ladens. Die Zeit ist dadurch auf manchen Geräten höher als vorher angezeigt, aber ehrlich.
- Der Problembericht nennt jeden Schritt beim Betreten des Spiels mit seiner Zeit und das längste Stück, in dem der Bildschirm nicht weiterlaufen konnte. Diese Zeile bleibt auch erhalten, wenn die Grafik neu eingerichtet wird (zum Beispiel nach einem Wechsel der Einstellungen).
- Bei langsamen Bildern nach einem Tippen steht im Bericht zusätzlich, wie lange das Lesen aus der Datenbank gedauert hat.
- Am Aussehen ändert sich nichts. Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.41.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.41.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.41.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.41.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.41.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
