Das Spiel wählt Vulkan nur noch, wo es wirklich schneller ist, und gibt der Grafikkarte weniger Arbeit. Das Bild bleibt genau gleich.

- Auf manchen Geräten war das Spiel mit Vulkan langsamer als mit OpenGL (zum Beispiel halb so viele Bilder je Sekunde). Jetzt misst das Spiel auf jedem Gerät, wie gleichmäßig die Bilder mit OpenGL und mit Vulkan kommen, und nimmt Vulkan nur, wenn es nicht langsamer ist. Dafür zeichnet es zuerst mit OpenGL und probiert Vulkan bei einem späteren Betreten einmal aus. Jede neue Version misst neu. Der Problembericht nennt beide Zeiten und die Wahl.
- Die Zeichenprogramme der Grafikkarte enthalten jetzt nur noch die Teile der aktuellen Jahreszeit. Bisher rechnete die Grafikkarte für jeden Bildpunkt den Code aller vier Jahreszeiten mit; auf manchen Tablets kostete das viel Zeit.
- Draußen zeichnet das Spiel die Häuser vor dem Boden. Was hinter einem Haus liegt, muss die Grafikkarte dadurch nicht mehr ausmalen.
- Der Problembericht nennt die Variante der Zeichenprogramme und zeigt, wie gleichmäßig die Bilder beim Scrollen außerhalb des Spiels kommen (Lernteil, Fragen, Listen). So lässt sich ein Ruckeln beim Scrollen genau einordnen.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.53.1**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.53.1-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.53.1-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.53.1-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.53.1-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
