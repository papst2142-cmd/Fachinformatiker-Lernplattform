Das 3D-Bild im Spiel kommt schneller auf den Bildschirm, weil es nicht mehr für jedes Bild kopiert wird. Das Bild sieht genau gleich aus.

- Bisher zeichnete das Spiel jedes 3D-Bild in einen eigenen Speicher; danach legte die Oberfläche für jedes Bild eine neue Fläche an und kopierte das ganze Bild hinein, erst dann kam es auf den Bildschirm. Auf Tablets wie dem Galaxy Tab A8 reichte die Zeit eines Bildschirmtakts dafür oft nicht. Jetzt zeichnet das Spiel abwechselnd in drei feste Bilder, und die Oberfläche zeigt das fertige Bild direkt, ohne Kopie. Die Grafikkarte hat dadurch je Bild weniger Arbeit, und das Bild ist früher zu sehen.
- Das Bild sieht in jeder Grafikstufe, bei Tag und Nacht, draußen und drinnen genau gleich aus wie bisher.
- Der neue Weg gilt für Android-Geräte und Linux. Unter Windows und am Mac zeichnet das Spiel vorerst wie bisher, weil die Grafik dort die Bilder nicht auf diese Art teilen kann; dort ändert sich nichts.
- Kann ein Gerät den neuen Weg nicht (zum Beispiel ohne passende Grafik), zeichnet das Spiel von allein wie bisher. Tritt dabei ein Fehler auf, wechselt es für den Rest der Sitzung auf den bisherigen Weg, statt ein schwarzes Bild zu zeigen. Der Problembericht („Bericht senden“) nennt, welcher Weg genutzt wird.
- Hatte das Spiel dein Gerät beim ersten Spielen auf 30 Bilder je Sekunde gestellt, misst es nach diesem Update einmal neu. Schafft dein Gerät jetzt 60 Bilder je Sekunde gleichmäßig, bekommt es wieder seine ursprüngliche Grafikstufe. Das geschieht nur, wenn du die Grafikstufe nie selbst gewählt hast; eine eigene Wahl bleibt immer.
- Das Stadtbau-Werkzeug zeichnet seine 3D-Ansicht auf dieselbe Weise.
- Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.21.0**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.21.0-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.21.0-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.21.0-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.21.0-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
