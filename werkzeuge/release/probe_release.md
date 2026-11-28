Gehen im Spiel ist auf Tablets und Handys gleichmäßiger, bei 30 und bei 60 Bildern je Sekunde.

- Der Bildschirm zeigt nur in festen Takten ein neues Bild (bei 60 Hz alle 16,7 Millisekunden). Bisher wartete das Programm nach jedem Bild eine bestimmte Zeit und bat dann um das nächste. Weil der Beginn eines Bilds selbst etwas wandert, kam das nächste Bild mal nach einem, mal nach zwei Takten. Bei 30 Bildern je Sekunde wechselten so kurze und lange Abstände, bei 60 fehlte ab und zu ein Bild. Jetzt zählt das Programm die Takte des Bildschirms selbst: bei 60 Bildern je Sekunde ist jeder Takt ein Bild, bei 30 genau jeder zweite.
- Wie weit die Figur, die Kamera und die Autos je Bild weitergehen, richtet sich jetzt nach der Zahl der Takte zwischen zwei gezeigten Bildern. Bisher zählte die gemessene Zeit zwischen zwei Zeichenvorgängen, die bis zu einen Takt danebenlag. Dann ging die Figur je Bild mal doppelt, mal gar nicht weit, und die Bewegung wirkte wie ein Vor und Zurück.
- Bleibst du vor einer Tür stehen, sucht das Spiel den Weg zur Tür schon im Hintergrund, während es kurz wartet, ob du weitergehst. Das Bild, in dem der Halt geschrieben wird, wird dadurch kürzer.
- Der Problembericht („Bericht senden“) zeigt bei langsamen Bildern jetzt auch die Takte des Bildschirms, welches Element einen Finger bekam und wie lange das dauerte, und jedes Bild, in dem die Figur oder die Kamera gegen die Gehrichtung ging.
- Am PC ändert sich nichts. Was im Spiel gezählt wird (Spielzeit, Wege, Aufgaben), bleibt genau gleich. Dein Spielstand und dein Lernstand bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.20.2**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.20.2-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.20.2-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.20.2-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.20.2-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
