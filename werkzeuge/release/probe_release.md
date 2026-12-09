Fehlerbehebungen an der neuen Darstellung (Godot, Test) unter Windows und Android.

- Die neue Darstellung öffnet sich wie die App: im Vollbild, wenn die App im Vollbild läuft, sonst als Fenster an derselben Stelle und in derselben Größe, auch bei mehreren Bildschirmen.
- Der Knopf „Grafikweg neu messen“ ist weg. Die neue Darstellung misst OpenGL und Vulkan jetzt von selbst, aber nur beim ersten Start, nach einem Update der App, nach einem neuen Grafiktreiber oder nach einem Update von Windows oder Android. Sie misst nie zweimal hintereinander.
- Die App friert beim Start der neuen Darstellung nicht mehr ein, auch wenn der Virenschutz das Spiel beim ersten Start länger prüft.
- Ruhigere Ladeanzeige: Das Startbild mit Ring und Prozentzahl bleibt vorn, bis alles geladen und gemessen ist, auch über den Neustart nach der Messung hinweg. Die Zahl läuft gleichmäßig von 0 bis 100 % und springt nicht. Die Stadt erscheint erst bei 100 %. Die Tafel während der Messung entfällt. In den ersten ein bis zwei Sekunden zeigt das Startbild den Ring noch ohne Zahl.
- Während die neue Darstellung läuft, gibt die App vorher nicht gebrauchten Speicher frei und rechnet im Hintergrund fast nichts.
- Der Problembericht enthält jetzt die Werte der neuen Darstellung: Grafikweg mit Messwerten, Ladezeiten jedes Starts und Bildzeiten.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.55.2**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.55.2-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.55.2-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.55.2-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.55.2-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
