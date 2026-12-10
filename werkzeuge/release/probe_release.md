Der Lernteil läuft auf Tablets und Handys ruhiger: weniger kurze Hänger nach dem Start und beim ersten Öffnen einzelner Seiten.

- Rechner und Optionen werden nach dem Start nur noch vorbereitet, wenn du gerade nichts tust (zwei Sekunden ohne Tippen, Rollen oder Seitenwechsel), und in kleinen Stücken statt in einem großen. Tippst oder rollst du, wartet die Vorbereitung.
- Die Karten des Rechners (Subnetting, RAID, USV und die anderen) werden dabei schon einmal vermessen. Der Wechsel zum Rechner und das erste Zeigen einer anderen Rechner-Karte gehen dadurch schneller.
- Der Problembericht wird erst nach dem Öffnen in das Textfeld gesetzt, damit sich die Seite ohne Hänger öffnet.
- Der Notizblock rechnet seine Listen und die Übersicht beim ersten Öffnen ganz im Hintergrund. Kurz nach dem Öffnen gibt es beim Rollen dadurch keinen langen Hänger mehr; die Seite erscheint weiter in einem Stück.
- Der Problembericht zeigt bei langsamen Bildern im Lernteil jetzt auch, was die App in diesem Moment getan hat (zum Beispiel Layout, eine bestimmte Seite vorbereiten, eine neue Fenstergröße), dazu jede längere Arbeit der Oberfläche. Unter Windows stehen dort zusätzlich die Bildraten aller Bildschirme und der Takt der Windows-Uhr.
- Lernstand und Spielstände bleiben erhalten.

### Herunterladen

**Fachinformatiker Lernplattform A 1.56.2**: privates Lernprogramm für die Ausbildung Fachinformatiker/in (Alphaversion „A“). Copyright Nico H, alle Rechte vorbehalten (siehe `LICENSE.txt`).

## Welche Datei für welches Gerät?

- **Windows:** `Fachinformatiker-Lernplattform-win-Setup.exe` herunterladen und starten. Das Programm ist nicht digital signiert. Erscheint „Der Computer wurde durch Windows geschützt“, auf „Weitere Informationen“ und dann „Trotzdem ausführen“ klicken.
- **Linux:** `Fachinformatiker-Lernplattform-A-1.56.2-AppImage.tar.gz` herunterladen und entpacken, dann `Fachinformatiker-Lernplattform.AppImage` doppelklicken. Die einzelne Datei `Fachinformatiker-Lernplattform.AppImage` braucht das Update im Programm; lädst du sie direkt, fehlt ihr das Recht „Als Programm ausführen“.
- **Android** (64-Bit, arm64-v8a): `Fachinformatiker-Lernplattform-A-1.56.2-android-arm64.apk` am Handy herunterladen und öffnen. Android fragt, ob der Browser Apps installieren darf.
- **macOS mit Apple-Chip (M1 bis M4):** `Fachinformatiker-Lernplattform-A-1.56.2-osx-arm64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- **macOS mit Intel-Prozessor (macOS 14 oder neuer):** `Fachinformatiker-Lernplattform-A-1.56.2-osx-x64.pkg`. Nicht signiert: nach dem ersten Öffnen unter „Systemeinstellungen“ → „Datenschutz & Sicherheit“ „Dennoch öffnen“ wählen. Neue Versionen kommen danach über das Update im Programm („Optionen“ → „Updates“).
- Die übrigen Dateien (`.nupkg`, `RELEASES…`, `releases.*.json`) braucht das Update im Programm. Lizenzen der Fremdbestandteile: `THIRD_PARTY_NOTICES.txt` (Übersicht) und `THIRD_PARTY_LICENSES.txt` (volle Texte).

## Prüfsummen (SHA-256)

Vergleiche die Prüfsumme der heruntergeladenen Datei mit dieser Liste (Windows: `certutil -hashfile <Datei> SHA256`, Linux und macOS: `sha256sum <Datei>` bzw. `shasum -a 256 <Datei>`).

| Datei | Größe (Bytes) | SHA-256 |
|---|---:|---|
| `Probe-1.txt` | 8 | `84a1cacf88394c5158e1be0a32905a9700d1aae224d14302773d7e4d0d0e61e0` |
| `Probe-2.txt` | 8 | `9b282b9417c402d06fba3dafcfb2203a2d5d78452315544a6c9dd756f2db27ec` |

Release-Seite: https://github.com/papst2142-cmd/Fachinformatiker-Lernplattform/releases
