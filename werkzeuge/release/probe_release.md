Unter Windows und Android lässt sich die Stadt jetzt zum Ausprobieren in einer neuen Darstellung ansehen.

- Neu in den Optionen unter „Grafik“: „Spiel: neue Darstellung (Test)“ mit der Wahl „Gewohnte Darstellung“ (Vorgabe, das Spiel wie bisher) oder „Godot (Test)“. Mit „Godot (Test)“ öffnet der Spiel-Knopf die Stadt in der neuen Darstellung: herumlaufen und ansehen, noch ohne Läden, Aufgaben und Bus. Beim Verlassen kommst du zurück in die Lernplattform.
- Beim ersten Start misst die neue Darstellung, ob OpenGL oder Vulkan auf dem Gerät schneller zeichnet, und nimmt den schnelleren Weg. Während der Messung zeigt eine Tafel mit einem Fortschrittsring, was gerade passiert. Kommt ein Weg 20 Sekunden lang nicht weiter, bricht die App die Messung ab und lässt diesen Weg weg. Das Ergebnis steht in den Optionen unter „Neue Darstellung nutzt“; der Knopf „Grafikweg neu messen“ misst beim nächsten Start noch einmal.
- In der neuen Darstellung führt am Bahnübergang eine flache Rampe vom Gehweg über die Gleise.
- Unter Linux und Mac ist „Godot (Test)“ ausgegraut; die neue Darstellung kommt dort mit einem späteren Update.
- Die App läuft jetzt ab Android 7 (bisher Android 6).
- Lernstand und Spielstände bleiben erhalten. Die neue Darstellung schreibt nichts in den Lernstand.

### Herunterladen

**Fachinformatiker Lernplattform A 1.55.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.55.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.55.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.55.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.55.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
