Das Spiel läuft jetzt nur noch in der neuen Darstellung (Godot), mit Zugreise in andere Städte.

- Mit dem Zug fährst du wieder in andere Städte und zurück: am Bahnhof steht der Fahrplan, Städte aus Inhaltspaketen kannst du dort laden und suchen.
- Das alte Spiel ist entfernt. Die Wahl der Darstellung in den Optionen entfällt; der Knopf „Spiel“ startet immer das neue Spiel. Das Paket für den PC wird dadurch deutlich kleiner.
- Fehlt dem Gerät die nötige 3D-Grafik, sagt ein Hinweis, warum das Spiel nicht startet und wo du es in den Optionen nachsehen kannst.
- Bei der Grafikstufe „Eigene“ übernimmt das Spiel deine einzelnen Grafikwerte; die festen Stufen bleiben, wie sie sind. Die Anzeige der Belastung kommt jetzt aus dem Spiel selbst.
- „Bericht senden“ behält die Gründe, aus denen Android das Spiel beendet hat, auch über mehrere Starts hinweg.
- Messfassung (nur in dieser Version): Beim Durchsehen durch Häuser misst das Spiel nacheinander mehrere Zeichenarten, bei jedem neuen Hinsehen die nächste. Eine davon ist neu: ein „Guckloch“, das nur einen Kreis um deine Figur durchsichtig macht. Oben im Bild steht dabei, welche Art gerade misst, und wie viele Bilder pro Sekunde das Spiel zeigt. Bei „Bericht senden“ steht für jede Art, wie flüssig das Bild war und wie schnell es sich nach dem Wegsehen erholt. Die Anzeige kommt in der nächsten Version wieder heraus.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.67.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.67.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.67.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.67.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.67.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
